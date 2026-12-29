import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';

test('material type screen is routed and exposes the requested fields', () => {
    const app = fs.readFileSync(new URL('../App.jsx', import.meta.url), 'utf8');
    const page = fs.readFileSync(new URL('./MaterialTypesPage.jsx', import.meta.url), 'utf8');

    assert.match(app, /activePage === 'material-types'.*MaterialTypesPage/s);
    for (const label of ['ID', 'Kodu', 'Tanımı', 'Statü', 'Tipkodu']) {
        assert.ok(page.includes(`label: '${label}'`) || page.includes(`>${label}<`), `${label} field is shown`);
    }
});
