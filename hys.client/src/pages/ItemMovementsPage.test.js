import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';

test('material movement list carries legacy filters, columns and labeled actions', async () => {
    const page = await readFile(new URL('./ItemMovementsPage.jsx', import.meta.url), 'utf8');

    assert.match(page, /Başlangıç Tarihi/);
    assert.match(page, /Bitiş Tarihi/);
    assert.match(page, /Çıkış Ambarı/);
    assert.match(page, /Giriş Ambarı/);
    assert.match(page, /Depo Transferi/);
    assert.match(page, /Hareket Türü/);
    assert.match(page, /Malzeme Hareket Detayı/);
    assert.match(page, /Vazgeç \(\{shortcutMap\.CLOSE_MODAL\}\)/);
    assert.match(page, /pageSize: 50/);
    assert.match(page, /Hareket Filtreleri/);
    assert.match(page, /setAppliedMovementFilters/);
    assert.match(page, /Malzeme Listesi/);
    assert.match(page, /itemTotalPages/);
});
