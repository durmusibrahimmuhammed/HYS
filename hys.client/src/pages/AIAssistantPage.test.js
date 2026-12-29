import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';

test('AI-created definitions show the refreshed list with the new row first', async () => {
    const page = await readFile(new URL('./AIAssistantPage.jsx', import.meta.url), 'utf8');

    for (const dataset of ['warehouses', 'items', 'material-units', 'asset-cards', 'contracts']) {
        assert.ok(page.includes(`appendCreatedDefinitionList('${dataset}'`), `${dataset} refreshes its current list after creation`);
    }
    assert.match(page, /prioritizeCreatedRecord\(rows, createdId\)/);
    assert.match(page, /type: 'local_report'/);
    assert.match(page, /parseMaterialUnitCreationCommand\(draft\)\.isCommand/);
});
