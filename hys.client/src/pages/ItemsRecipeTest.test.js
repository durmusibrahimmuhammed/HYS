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

test('material editor separates details, recipe, and attachments while keeping list and filter views', async () => {
    const page = await readFile(new URL('./ItemsPage.jsx', import.meta.url), 'utf8');

    assert.match(page, /<PageViewTabs activeView="list" onChange=\{\(view\) => setIsFilterView\(view === 'filters'\)\} \/>/);
    assert.match(page, /aria-label="Malzeme düzenleme sekmeleri"/);
    for (const [tab, label] of [['details', 'Malzeme Bilgileri'], ['recipe', 'Reçete'], ['attachments', 'Dosyalar']]) {
        assert.match(page, new RegExp(`\\['${tab}', '${label}'\\]`));
        assert.match(page, new RegExp(`id="item-editor-panel-${tab}"`));
    }
    assert.match(page, /Dosya eklemek için önce malzeme kartını kaydedin/);
});
