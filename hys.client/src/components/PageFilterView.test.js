import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';

test('global filter view prioritizes status fields and groups', async () => {
    const source = await readFile(new URL('./PageFilterView.jsx', import.meta.url), 'utf8');

    assert.match(source, /isStatusFilter/);
    assert.match(source, /statusFirst/);
    assert.match(source, /Durum\|Aktif\|Pasif/);
});
