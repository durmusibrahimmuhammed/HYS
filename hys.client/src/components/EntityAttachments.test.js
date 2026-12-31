import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';

const pageFiles = [
    ['ItemsPage.jsx', 'items'],
    ['WarehousesPage.jsx', 'warehouses'],
    ['CurrentsPage.jsx', 'currents'],
    ['FixedAssetsPage.jsx', 'assets'],
    ['PersonnelPage.jsx', 'personnel'],
];

test('record attachments are managed inside each edit form and viewed from the list toolbar', async () => {
    for (const [fileName, entityType] of pageFiles) {
        const page = await readFile(new URL(`../pages/${fileName}`, import.meta.url), 'utf8');
        assert.match(
            page,
            new RegExp(`<EntityAttachments entityType="${entityType}" entityId=\\{editingId\\} permissionModule="[^"]+" embedded \\/>`),
            `${fileName} should put file management in its edit form`
        );
        assert.match(
            page,
            new RegExp(`<EntityAttachments entityType="${entityType}" entityId=\\{[^}]+\\} permissionModule="[^"]+" \\/>`),
            `${fileName} should expose default-file viewing from the selected list row`
        );
    }

    const component = await readFile(new URL('./EntityAttachments.jsx', import.meta.url), 'utf8');
    assert.match(component, /iconOnly\s+title="Varsayılan dosyayı görüntüle"/);
    assert.match(component, /title="Dosyayı görüntüle"\s+aria-label=\{`Dosyayı görüntüle: \$\{attachment\.fileName\}`\}\s+onClick=\{\(\) => viewAttachment\(attachment\)\}/);
    assert.match(component, /<section style=\{\{ display: 'grid', gap: '10px'/);
    assert.doesNotMatch(component, /window\.open/);
    for (const kind of ['image', 'pdf', 'spreadsheet', 'word', 'text']) {
        assert.match(component, new RegExp(`kind: '${kind}'`));
    }
    assert.match(component, /role="dialog" aria-modal="true"/);
});
