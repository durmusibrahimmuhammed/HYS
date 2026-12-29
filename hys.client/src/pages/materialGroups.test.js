import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';

test('material group screen is routed and requires a linked scope', () => {
    const app = fs.readFileSync(new URL('../App.jsx', import.meta.url), 'utf8');
    const page = fs.readFileSync(new URL('./MaterialGroupsPage.jsx', import.meta.url), 'utf8');

    assert.match(app, /activePage === 'material-groups'.*MaterialGroupsPage/s);
    for (const label of ['ID', 'Kodu', 'Tanımı', 'Kapsam', 'Statü']) {
        assert.ok(page.includes(`label: '${label}'`) || page.includes(`>${label}<`), `${label} field is shown`);
    }
    assert.match(page, /<select required value={form\.materialScopeId}/);
    assert.match(page, /materialScopeId: Number\(form\.materialScopeId\)/);
});
