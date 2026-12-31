import PageViewTabs from './PageViewTabs';
import React from 'react';

function textFromNode(node) {
    if (typeof node === 'string' || typeof node === 'number') return String(node);
    if (Array.isArray(node)) return node.map(textFromNode).join(' ');
    if (node?.props?.children) return textFromNode(node.props.children);
    return '';
}

function isStatusFilter(node) {
    const title = String(node?.props?.title || '').trim();
    if (/^durum$/iu.test(title) || /status/iu.test(title)) return true;
    const text = textFromNode(node);
    return /(^|\s)(Durum|Aktif|Pasif)(\s|$)/iu.test(text);
}

function statusFirst(nodes) {
    const values = React.Children.toArray(nodes);
    return [
        ...values.filter(isStatusFilter),
        ...values.filter((node) => !isStatusFilter(node)),
    ];
}

export default function PageFilterView({ title, children, onApply, onClear }) {
    const orderedChildren = statusFirst(children);
    return (
        <section className="hys-page-filter-view" aria-label={`${title} filtreleri`}>
            <header className="hys-page-filter-view__header">
                <div>
                    <h1>{title} · Filtre</h1>
                    <p>Liste sonuçlarını daraltmak için alanları doldurun.</p>
                </div>
                <PageViewTabs activeView="filters" onChange={(view) => {
                    if (view === 'list') onApply();
                }} />
            </header>
            <footer className="hys-page-filter-view__actions">
                <button type="button" className="hys-page-filter-view__clear" onClick={onClear}>
                    Filtreleri Temizle
                </button>
                <button type="button" className="hys-page-filter-view__apply" onClick={onApply}>
                    Uygula
                </button>
            </footer>
            <div className="hys-page-filter-view__fields">
                {orderedChildren}
            </div>
        </section>
    );
}

export function PageFilterGroup({ title, children }) {
    const orderedFields = statusFirst(children);
    return (
        <fieldset className="hys-page-filter-group">
            <legend>{title}</legend>
            <div className="hys-page-filter-group__fields">{orderedFields}</div>
        </fieldset>
    );
}
