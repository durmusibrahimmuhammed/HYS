import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';

test('material subgroup screen is routed and requires a linked group', () => {
    const app = fs.readFileSync(new URL('../App.jsx', import.meta.url), 'utf8');
    const page = fs.readFileSync(new URL('./MaterialSubgroupsPage.jsx', import.meta.url), 'utf8');

    assert.match(app, /activePage === 'material-subgroups'.*MaterialSubgroupsPage/s);
    for (const label of ['ID', 'Kodu', 'Tanımı', 'Grup', 'Statü']) {
        assert.ok(page.includes(`label: '${label}'`) || page.includes(`>${label}<`), `${label} field is shown`);
    }
    assert.match(page, /<select required value={form\.materialGroupId}/);
    assert.match(page, /materialGroupId: Number\(form\.materialGroupId\)/);
});
