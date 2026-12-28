export default function PageViewTabs({ activeView = 'list', onChange }) {
    return (
        <div className="hys-page-view-tabs" role="tablist" aria-label="Liste ve filtre sekmeleri">
            <button
                type="button"
                role="tab"
                aria-selected={activeView === 'list'}
                className={activeView === 'list' ? 'is-active' : ''}
                onClick={() => onChange('list')}
            >
                Liste
            </button>
            <button
                type="button"
                role="tab"
                aria-selected={activeView === 'filters'}
                className={activeView === 'filters' ? 'is-active' : ''}
                onClick={() => onChange('filters')}
            >
                Filtre
            </button>
        </div>
    );
}
