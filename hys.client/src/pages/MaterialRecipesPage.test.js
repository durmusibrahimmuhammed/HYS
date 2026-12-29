import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';

test('Material recipes page manages output items and component lines', async () => {
    const page = await readFile(new URL('./MaterialRecipesPage.jsx', import.meta.url), 'utf8');

    assert.match(page, /07 Reçete Listesi/);
    assert.match(page, /Mamül \/ Yarı Mamül/);
    assert.match(page, /Kullanılan Malzemeler/);
    assert.match(page, /RECIPES_URL.*\/by-item/);
    assert.match(page, /item\.isActive && Number\(item\.id\) !== Number\(form\.outputItemId\)/);
});
