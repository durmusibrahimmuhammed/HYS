import PageViewTabs from './PageViewTabs';

export default function PageFilterView({ title, children, onApply, onClear }) {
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
            <div className="hys-page-filter-view__fields">
                {children}
            </div>
            <footer className="hys-page-filter-view__actions">
                <button type="button" className="hys-page-filter-view__clear" onClick={onClear}>
                    Filtreleri Temizle
                </button>
                <button type="button" className="hys-page-filter-view__apply" onClick={onApply}>
                    Uygula
                </button>
            </footer>
        </section>
    );
}

export function PageFilterGroup({ title, children }) {
    return (
        <fieldset className="hys-page-filter-group">
            <legend>{title}</legend>
            <div className="hys-page-filter-group__fields">{children}</div>
        </fieldset>
    );
}
