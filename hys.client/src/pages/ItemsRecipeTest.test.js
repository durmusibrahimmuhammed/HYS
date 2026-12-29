import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';

test('Material card editing exposes recipe lines for mamul categories', async () => {
    const page = await readFile(new URL('./ItemsPage.jsx', import.meta.url), 'utf8');

    assert.match(page, /<option value="Yarı Mamül">Yarı Mamül<\/option>/);
    assert.match(page, /<option value="Mamül">Mamül<\/option>/);
    assert.match(page, /api\/material-recipes\/by-item/);
    assert.match(page, /Malzeme Satırı Ekle/);
    assert.match(page, /item\.isActive && \(editingId === null \|\| Number\(item\.id\) !== Number\(editingId\)\)/);
});
