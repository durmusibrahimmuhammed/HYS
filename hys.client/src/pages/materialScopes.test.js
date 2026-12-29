import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';

test('material scope screen is routed and exposes scope fields', () => {
    const app = fs.readFileSync(new URL('../App.jsx', import.meta.url), 'utf8');
    const page = fs.readFileSync(new URL('./MaterialScopesPage.jsx', import.meta.url), 'utf8');

    assert.match(app, /activePage === 'material-scopes'.*MaterialScopesPage/s);
    for (const label of ['ID', 'Kodu', 'Tanımı', 'Aktif']) {
        assert.ok(page.includes(`label: '${label}'`) || page.includes(`>${label}<`), `${label} field is shown`);
    }
});
