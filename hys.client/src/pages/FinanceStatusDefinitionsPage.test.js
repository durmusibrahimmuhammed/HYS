import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';

test('Finance status definition page supports one default status', async () => {
    const page = await readFile(new URL('./FinanceStatusDefinitionsPage.jsx', import.meta.url), 'utf8');

    assert.match(page, /kind: 'status'/);
    assert.match(page, /Varsayılan durum/);
    assert.match(page, /isDefault: Boolean\(row\.isDefault\)/);
    assert.match(page, /isDefault: event\.target\.checked/);
});
