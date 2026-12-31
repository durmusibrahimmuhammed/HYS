import { useCallback, useEffect, useRef, useState } from 'react';
import { apiFetch, readApiError } from '../apiClient';
import { hasPermission } from '../auth/permissionAccess';
import ActionButton from './ActionButton';
import * as XLSX from 'xlsx';

const API_URL = 'https://localhost:7027/api/entity-attachments';
const FILE_ACCEPT = '.pdf,.png,.jpg,.jpeg,.gif,.webp,.doc,.docx,.xls,.xlsx,.csv,.txt';

function EntityAttachments({ entityType, entityId, permissionModule, embedded = false }) {
    const [attachments, setAttachments] = useState([]);
    const [file, setFile] = useState(null);
    const [makeDefault, setMakeDefault] = useState(false);
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState('');
    const [errorOwnerUrl, setErrorOwnerUrl] = useState('');
    const [attachmentsOwnerUrl, setAttachmentsOwnerUrl] = useState('');
    const [preview, setPreview] = useState(null);
    const fileInputRef = useRef(null);
    const canRead = hasPermission(`${permissionModule}.read`);
    const canUpdate = hasPermission(`${permissionModule}.update`);
    const canDelete = hasPermission(`${permissionModule}.delete`);
    const entityUrl = entityId ? `${API_URL}/${entityType}/${entityId}` : '';
    const currentAttachments = attachmentsOwnerUrl === entityUrl ? attachments : [];
    const defaultAttachment = currentAttachments.find((attachment) => attachment.isDefault);

    const showError = useCallback((message) => {
        setError(message);
        setErrorOwnerUrl(entityUrl);
    }, [entityUrl]);

    const loadAttachments = useCallback(async () => {
        if (!entityUrl || !canRead) {
            setAttachments([]);
            setAttachmentsOwnerUrl(entityUrl);
            return;
        }

        const response = await apiFetch(entityUrl);
        if (!response.ok) throw new Error(await readApiError(response, 'Dosyalar yüklenemedi.'));
        setAttachments(await response.json());
        setAttachmentsOwnerUrl(entityUrl);
    }, [canRead, entityUrl]);

    useEffect(() => {
        let cancelled = false;
        if (!entityUrl || !canRead) return undefined;

        apiFetch(entityUrl)
            .then(async (response) => {
                if (!response.ok) throw new Error(await readApiError(response, 'Dosyalar yüklenemedi.'));
                return response.json();
            })
            .then((items) => {
                if (!cancelled) {
                    setAttachments(items);
                    setAttachmentsOwnerUrl(entityUrl);
                }
            })
            .catch((loadError) => {
                if (!cancelled) showError(loadError.message);
            });

        return () => { cancelled = true; };
    }, [canRead, entityUrl, showError]);

    useEffect(() => {
        const objectUrl = preview?.objectUrl;
        return () => {
            if (objectUrl) URL.revokeObjectURL(objectUrl);
        };
    }, [preview?.objectUrl]);

    const upload = async () => {
        if (!file || !canUpdate || !entityUrl) return;

        setBusy(true);
        showError('');
        try {
            const body = new FormData();
            body.append('file', file);
            body.append('isDefault', String(makeDefault));
            const response = await apiFetch(entityUrl, { method: 'POST', body });
            if (!response.ok) throw new Error(await readApiError(response, 'Dosya yüklenemedi.'));
            setFile(null);
            if (fileInputRef.current) fileInputRef.current.value = '';
            await loadAttachments();
            setMakeDefault(false);
        } catch (uploadError) {
            showError(uploadError.message);
        } finally {
            setBusy(false);
        }
    };

    const chooseDefault = async (attachmentId) => {
        setBusy(true);
        showError('');
        try {
            const response = await apiFetch(`${entityUrl}/${attachmentId}/default`, { method: 'PUT' });
            if (!response.ok) throw new Error(await readApiError(response, 'Varsayılan dosya seçilemedi.'));
            await loadAttachments();
        } catch (updateError) {
            showError(updateError.message);
        } finally {
            setBusy(false);
        }
    };

    const deleteAttachment = async (attachmentId) => {
        setBusy(true);
        showError('');
        try {
            const response = await apiFetch(`${entityUrl}/${attachmentId}`, { method: 'DELETE' });
            if (!response.ok) throw new Error(await readApiError(response, 'Dosya silinemedi.'));
            await loadAttachments();
        } catch (deleteError) {
            showError(deleteError.message);
        } finally {
            setBusy(false);
        }
    };

    const viewAttachment = async (attachment) => {
        if (!attachment) return;
        showError('');
        let objectUrl;
        try {
            const response = await apiFetch(`${entityUrl}/${attachment.id}/content`);
            if (!response.ok) throw new Error(await readApiError(response, 'Dosya görüntülenemedi.'));
            const blob = await response.blob();
            const extension = attachment.fileName.split('.').pop()?.toLowerCase() || '';
            let content;

            if (blob.type.startsWith('image/')) {
                objectUrl = URL.createObjectURL(blob);
                content = { kind: 'image', url: objectUrl };
            } else if (blob.type === 'application/pdf') {
                objectUrl = URL.createObjectURL(blob);
                content = { kind: 'pdf', url: objectUrl };
            } else if (['xlsx', 'xls', 'csv'].includes(extension)) {
                const workbook = XLSX.read(await blob.arrayBuffer(), { type: 'array', cellDates: true });
                const sheets = workbook.SheetNames.map((name) => ({
                    name,
                    rows: XLSX.utils.sheet_to_json(workbook.Sheets[name], {
                        header: 1,
                        defval: '',
                        range: { s: { r: 0, c: 0 }, e: { r: 499, c: 29 } },
                    }),
                }));
                objectUrl = URL.createObjectURL(blob);
                content = { kind: 'spreadsheet', url: objectUrl, sheets, selectedSheet: sheets[0]?.name || '' };
            } else if (['docx'].includes(extension)) {
                const mammoth = await import('mammoth/mammoth.browser');
                const result = await mammoth.convertToHtml({ arrayBuffer: await blob.arrayBuffer() });
                const document = new DOMParser().parseFromString(result.value, 'text/html');
                objectUrl = URL.createObjectURL(blob);
                content = { kind: 'word', url: objectUrl, text: document.body.textContent || '' };
            } else if (extension === 'txt') {
                objectUrl = URL.createObjectURL(blob);
                content = { kind: 'text', url: objectUrl, text: await blob.text() };
            } else {
                objectUrl = URL.createObjectURL(blob);
                content = { kind: 'download', url: objectUrl };
            }

            setPreview({
                fileName: attachment.fileName,
                objectUrl,
                ...content,
            });
        } catch (viewError) {
            if (objectUrl) URL.revokeObjectURL(objectUrl);
            showError(viewError.message);
        }
    };

    const viewDefault = () => viewAttachment(defaultAttachment);

    const closePreview = () => {
        setPreview(null);
    };

    if (!canRead) return null;

    if (!embedded) {
        return (
            <>
                <ActionButton
                    action="detail"
                    variant="secondary"
                    iconOnly
                    title="Varsayılan dosyayı görüntüle"
                    aria-label="Varsayılan dosyayı görüntüle"
                    disabled={!entityId || !defaultAttachment}
                    onClick={viewDefault}
                >
                    Varsayılan dosyayı görüntüle
                </ActionButton>
                {error && errorOwnerUrl === entityUrl && <span role="alert" style={{ color: '#b91c1c', fontSize: '12px' }}>{error}</span>}
                {preview && <AttachmentPreview preview={preview} onClose={closePreview} onSelectSheet={(name) => setPreview((current) => ({ ...current, selectedSheet: name }))} />}
            </>
        );
    }

    return (
        <>
            <section style={{ display: 'grid', gap: '10px', marginTop: '6px', padding: '14px', border: '1px solid #e2e8f0', borderRadius: '8px', background: '#f8fafc' }}>
                <div>
                    <strong style={{ fontSize: '14px' }}>Ekli Dosyalar</strong>
                    <div style={{ marginTop: '3px', fontSize: '12px', color: '#64748b' }}>PDF, görsel ve Office dosyaları; en fazla 10 MB.</div>
                </div>
                {error && errorOwnerUrl === entityUrl && <div role="alert" style={{ color: '#b91c1c', fontSize: '13px' }}>{error}</div>}
                {currentAttachments.length === 0 ? (
                    <p style={{ margin: 0, padding: '10px', background: '#fff', borderRadius: '6px', color: '#64748b', fontSize: '13px' }}>Bu kayda henüz dosya eklenmemiş.</p>
                ) : (
                    <ul style={{ display: 'grid', gap: '8px', margin: 0, padding: 0, listStyle: 'none' }}>
                        {currentAttachments.map((attachment) => (
                            <li key={attachment.id} style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: '8px', padding: '9px', border: '1px solid #e2e8f0', borderRadius: '6px', background: '#fff' }}>
                                <span style={{ flex: '1 1 200px', overflowWrap: 'anywhere', fontSize: '13px' }}>
                                    {attachment.fileName}
                                    {attachment.isDefault && <strong style={{ marginLeft: '8px', color: '#166534', fontSize: '12px' }}>Varsayılan</strong>}
                                </span>
                                <ActionButton
                                    action="detail"
                                    variant="secondary"
                                    iconOnly
                                    title="Dosyayı görüntüle"
                                    aria-label={`Dosyayı görüntüle: ${attachment.fileName}`}
                                    onClick={() => viewAttachment(attachment)}
                                >
                                    Dosyayı görüntüle
                                </ActionButton>
                                {canUpdate && <ActionButton action="edit" variant="secondary" disabled={busy || attachment.isDefault} onClick={() => chooseDefault(attachment.id)}>Varsayılan seç</ActionButton>}
                                {canDelete && <ActionButton action="delete" variant="secondary" disabled={busy} onClick={() => deleteAttachment(attachment.id)}>Sil</ActionButton>}
                            </li>
                        ))}
                    </ul>
                )}
                {canUpdate && (
                    <div style={{ display: 'grid', gap: '9px', paddingTop: '10px', borderTop: '1px solid #e2e8f0' }}>
                        <label style={{ display: 'grid', gap: '6px', fontSize: '13px', fontWeight: 600 }}>
                            Dosya seç
                            <input ref={fileInputRef} type="file" accept={FILE_ACCEPT} onChange={(event) => setFile(event.target.files?.[0] || null)} />
                        </label>
                        <label style={{ display: 'flex', alignItems: 'center', gap: '8px', fontSize: '13px' }}>
                            <input type="checkbox" checked={makeDefault} onChange={(event) => setMakeDefault(event.target.checked)} />
                            Varsayılan dosya olarak ayarla
                        </label>
                        <div style={{ display: 'flex', justifyContent: 'flex-end' }}>
                            <ActionButton action="add" variant="secondary" disabled={!file || busy} onClick={upload}>{busy ? 'İşleniyor…' : 'Dosya Yükle'}</ActionButton>
                        </div>
                    </div>
                )}
            </section>
            {preview && <AttachmentPreview preview={preview} onClose={closePreview} onSelectSheet={(name) => setPreview((current) => ({ ...current, selectedSheet: name }))} />}
        </>
    );
}

function AttachmentPreview({ preview, onClose, onSelectSheet }) {
    const isSpreadsheet = preview.kind === 'spreadsheet';
    const activeSheet = preview.sheets?.find((sheet) => sheet.name === preview.selectedSheet);

    return (
        <div className="hys-full-page-editor" role="presentation">
            <section role="dialog" aria-modal="true" aria-labelledby="attachment-preview-title" style={{ display: 'flex', flexDirection: 'column', width: 'min(1000px, 96vw)', height: 'min(88vh, 900px)', padding: '18px', borderRadius: '10px', background: '#fff', color: '#1e293b', boxShadow: '0 12px 40px #0003' }}>
                <div style={{ display: 'flex', alignItems: 'center', gap: '10px', paddingBottom: '12px', borderBottom: '1px solid #e2e8f0' }}>
                    <h2 id="attachment-preview-title" style={{ flex: 1, margin: 0, fontSize: '17px', overflowWrap: 'anywhere' }}>{preview.fileName}</h2>
                    <ActionButton action="cancel" variant="secondary" aria-label="Önizlemeyi kapat" title="Önizlemeyi kapat" onClick={onClose}>Kapat</ActionButton>
                </div>
                <div style={{ flex: 1, minHeight: 0, overflow: 'auto', marginTop: '12px' }}>
                    {preview.kind === 'image' && <img src={preview.url} alt={preview.fileName} style={{ display: 'block', maxWidth: '100%', maxHeight: '100%', margin: 'auto', objectFit: 'contain' }} />}
                    {preview.kind === 'pdf' && <iframe title={preview.fileName} src={preview.url} style={{ width: '100%', height: '100%', minHeight: '500px', border: 0 }} />}
                    {isSpreadsheet && (
                        <div style={{ display: 'grid', gap: '10px' }}>
                            {preview.sheets.length > 1 && (
                                <label style={{ display: 'flex', alignItems: 'center', gap: '8px', fontSize: '13px' }}>
                                    Çalışma sayfası
                                    <select value={preview.selectedSheet} onChange={(event) => onSelectSheet(event.target.value)}>
                                        {preview.sheets.map((sheet) => <option key={sheet.name} value={sheet.name}>{sheet.name}</option>)}
                                    </select>
                                </label>
                            )}
                            {activeSheet?.rows.length ? (
                                <div style={{ overflow: 'auto', border: '1px solid #cbd5e1', borderRadius: '6px' }}>
                                    <table style={{ borderCollapse: 'collapse', fontSize: '13px' }}>
                                        <tbody>
                                            {activeSheet.rows.map((row, rowIndex) => (
                                                <tr key={rowIndex}>
                                                    {row.map((cell, cellIndex) => {
                                                        const Cell = rowIndex === 0 ? 'th' : 'td';
                                                        return <Cell key={cellIndex} style={{ minWidth: '100px', maxWidth: '320px', padding: '7px 9px', border: '1px solid #e2e8f0', textAlign: 'left', overflowWrap: 'anywhere', background: rowIndex === 0 ? '#f1f5f9' : '#fff' }}>{String(cell)}</Cell>;
                                                    })}
                                                </tr>
                                            ))}
                                        </tbody>
                                    </table>
                                </div>
                            ) : <p>Bu çalışma sayfası boş.</p>}
                            <small style={{ color: '#64748b' }}>Önizlemede en fazla 500 satır ve 30 sütun gösterilir.</small>
                        </div>
                    )}
                    {preview.kind === 'word' && <pre style={{ margin: 0, whiteSpace: 'pre-wrap', overflowWrap: 'anywhere', font: 'inherit', lineHeight: 1.6 }}>{preview.text.trim() || 'Belgede görüntülenecek metin bulunamadı.'}</pre>}
                    {preview.kind === 'text' && <pre style={{ margin: 0, whiteSpace: 'pre-wrap', overflowWrap: 'anywhere', font: 'inherit' }}>{preview.text}</pre>}
                    {preview.kind === 'download' && (
                        <p style={{ padding: '18px', color: '#475569' }}>
                            Bu Word dosyası tarayıcı içi önizlemeyi desteklemiyor. Dosyayı indirip görüntüleyebilirsiniz.
                        </p>
                    )}
                </div>
                {preview.url && (
                    <div style={{ display: 'flex', justifyContent: 'flex-end', paddingTop: '10px' }}>
                        <a href={preview.url} download={preview.fileName} style={{ color: '#2563eb', fontSize: '13px' }}>Dosyayı indir</a>
                    </div>
                )}
            </section>
        </div>
    );
}

export default EntityAttachments;
