import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';

test('FHS line table uses saved column layout and row editing interactions', async () => {
    const page = await readFile(new URL('./FinanceMovementsPage.jsx', import.meta.url), 'utf8');

    assert.match(page, /useTablePreferences\('finance-movement-lines'/);
    assert.match(page, /useColumnLayout\('finance-movement-lines'/);
    assert.match(page, /onDoubleClick=\{\(\) => openLineEditor\(index\)\}/);
    assert.match(page, /shortcutMap\.EDIT_RECORD/);
    assert.match(page, /<ActionButton action="add" variant="secondary" onClick=\{\(\) => openLineEditor\(\)\}>/);
    assert.match(page, /<ColumnVisibilityMenu/);
});

test('Finance movement table selects on click and edits on double click', async () => {
    const page = await readFile(new URL('./FinanceMovementsPage.jsx', import.meta.url), 'utf8');

    assert.match(page, /onClick=\{\(\) => setSelected\(row\)\}/);
    assert.match(page, /onDoubleClick=\{\(\) => canUpdate && openEdit\(row\)\}/);
    assert.match(page, /Detay görmek için tek tıkla; düzenlemek için çift tıkla/);
    assert.doesNotMatch(page, /<div className="finance-detail-heading">[\s\S]*?<ActionButton[\s\S]*?action="edit"/);
});

test('Finance movement filter screen includes a status selector and active filter count', async () => {
    const page = await readFile(new URL('./FinanceMovementsPage.jsx', import.meta.url), 'utf8');

    assert.match(page, /key === 'statusName'/);
    assert.match(page, /orderedStatusDefinitions\.map/);
    assert.match(page, /Filtrelenen:/);
    assert.match(page, /Filtre aktif/);
    assert.match(page, /\['Durum', \[\['statusName', 'Durum'\]\]\]/);
    assert.match(page, /<div style=\{\{ margin: '12px 0 10px' \}\}>[\s\S]*?<PageViewTabs activeView="list"/);
    assert.doesNotMatch(page, />Yenile</);
});
