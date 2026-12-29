import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';

test('list and filter controls use browser-style tabs', async () => {
    const tabs = await readFile(new URL('./PageViewTabs.jsx', import.meta.url), 'utf8');
    const styles = await readFile(new URL('../index.css', import.meta.url), 'utf8');

    assert.match(tabs, /role="tablist"/);
    assert.match(tabs, /aria-selected=\{activeView === 'list'\}/);
    assert.match(tabs, /Filtre\s*<\/button>/);
    assert.match(styles, /\.hys-page-view-tabs button\.is-active\s*\{[^}]*border-bottom-color:\s*#fff/s);
    assert.match(styles, /\.hys-page-filter-view__header\s*\{[^}]*flex-direction:\s*column;[^}]*align-items:\s*flex-start/s);
});

test('list management actions appear above their data tables', async () => {
    const groupedPages = [
        'AssetCustodiesPage.jsx',
        'CurrentDefinitionsPage.jsx',
        'CurrentsPage.jsx',
        'FinanceMovementsPage.jsx',
        'FixedAssetsPage.jsx',
        'ItemMovementsPage.jsx',
        'ItemsPage.jsx',
        'ProgressBillingsPage.jsx',
        'SalesContractsPage.jsx',
        'WarehousesPage.jsx',
        'WarehouseTransfersPage.jsx',
        'WorkOrderDefinitionsPage.jsx',
        'WorkOrdersPage.jsx',
    ];
    const pages = [
        'AssetCustodiesPage.jsx',
        'CurrentDefinitionsPage.jsx',
        'CurrentsPage.jsx',
        'FinanceMovementsPage.jsx',
        'FixedAssetsPage.jsx',
        'ItemMovementsPage.jsx',
        'ItemsPage.jsx',
        'ProgressBillingsPage.jsx',
        'SalesContractsPage.jsx',
        'WarehousesPage.jsx',
        'WarehouseTransfersPage.jsx',
        'WorkOrderDefinitionsPage.jsx',
        'WorkOrdersPage.jsx',
    ];

    for (const name of pages) {
        const page = await readFile(new URL(`../pages/${name}`, import.meta.url), 'utf8');
        const groupingIndex = groupedPages.includes(name) && name !== 'ItemMovementsPage.jsx'
            ? page.indexOf('<ColumnGroupingBar')
            : -1;
        const actionsIndex = page.indexOf('className="hys-table-actions"');
        const tableIndex = page.indexOf('<table', actionsIndex);

        assert.ok(actionsIndex >= 0 && tableIndex > actionsIndex, `${name} must render table actions before its table`);
        if (groupingIndex >= 0) {
            assert.ok(groupingIndex > actionsIndex && tableIndex > groupingIndex, `${name} must render the grouping area between table actions and the table`);
        }
        if (name === 'ItemMovementsPage.jsx') {
            const movementGroupingIndex = page.indexOf('<ColumnGroupingBar columns={MOVEMENT_COLUMNS}');
            const movementActionsIndex = page.lastIndexOf('{renderTableActions()}', movementGroupingIndex);
            assert.ok(movementGroupingIndex >= 0 && movementActionsIndex >= 0, 'Movement actions must precede the grouping area');
        }
    }
});

test('grouping areas stay separate from the table action toolbar', async () => {
    const groupingBar = await readFile(new URL('./ColumnGroupingBar.jsx', import.meta.url), 'utf8');
    const styles = await readFile(new URL('../index.css', import.meta.url), 'utf8');

    assert.match(groupingBar, /className="hys-column-grouping-bar"/);
    assert.match(groupingBar, /Gruplama:/);
    assert.match(groupingBar, /Sütun başlığını buraya bırak/);
    assert.match(styles, /\.hys-column-grouping-bar\s*\{/);
});

test('global navigation menus stay above full-page editors', async () => {
    const app = await readFile(new URL('../App.jsx', import.meta.url), 'utf8');
    const styles = await readFile(new URL('../index.css', import.meta.url), 'utf8');
    const menuZIndex = Number(app.match(/const NAV_MENU_Z_INDEX = (\d+)/)?.[1]);
    const backdropZIndex = Number(app.match(/const NAV_MENU_BACKDROP_Z_INDEX = (\d+)/)?.[1]);
    const editorZIndex = Number(styles.match(/\.hys-full-page-editor\s*\{[^}]*z-index:\s*(\d+)/s)?.[1]);
    const topmostEditorZIndex = Number(styles.match(/\.hys-full-page-editor--topmost\s*\{[^}]*z-index:\s*(\d+)/s)?.[1]);

    assert.ok(menuZIndex > editorZIndex, 'navigation menu must layer above full-page editors');
    assert.ok(menuZIndex > topmostEditorZIndex, 'navigation menu must layer above nested picker overlays');
    assert.ok(backdropZIndex < menuZIndex, 'menu backdrop must remain below its menu');
    assert.match(app, /zIndex: NAV_MENU_BACKDROP_Z_INDEX/);
    assert.match(app, /zIndex: NAV_MENU_Z_INDEX/);
});

test('finance, current, and work-order lists use shared column controls', async () => {
    for (const name of ['FinanceMovementsPage.jsx', 'CurrentsPage.jsx', 'CurrentDefinitionsPage.jsx', 'WorkOrdersPage.jsx']) {
        const page = await readFile(new URL(`../pages/${name}`, import.meta.url), 'utf8');

        assert.match(page, /ColumnVisibilityMenu/, `${name} must allow columns to be hidden and restored`);
        assert.match(page, /useColumnLayout/, `${name} must use shared column ordering and visibility state`);
        assert.match(page, /useTablePreferences/, `${name} must persist column widths`);
        assert.match(page, /onResizeStart=/, `${name} must allow resizing column headers`);
    }
});
