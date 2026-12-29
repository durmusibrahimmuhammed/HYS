import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';

test('global page tabs are left aligned and default to list view', async () => {
    const [tabs, css] = await Promise.all([
        readFile(new URL('../components/PageViewTabs.jsx', import.meta.url), 'utf8'),
        readFile(new URL('../index.css', import.meta.url), 'utf8'),
    ]);

    assert.match(tabs, /activeView = 'list'/);
    assert.match(css, /\.hys-page-view-tabs\s*\{[\s\S]*margin-right:\s*auto/);
    assert.match(css, /\.hys-page-view-tabs\s*\{[\s\S]*margin-left:\s*0/);
});

test('work orders page has no refresh action', async () => {
    const page = await readFile(new URL('./WorkOrdersPage.jsx', import.meta.url), 'utf8');
    assert.doesNotMatch(page, />Yenile</);
});
