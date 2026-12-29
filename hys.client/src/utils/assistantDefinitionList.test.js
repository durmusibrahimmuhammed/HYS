import assert from 'node:assert/strict';
import test from 'node:test';
import { prioritizeCreatedRecord } from './assistantDefinitionList.js';

test('puts the newly created record first so it appears in the current-list preview', () => {
    const rows = Array.from({ length: 20 }, (_, index) => ({ id: index + 1 }));

    assert.deepEqual(
        prioritizeCreatedRecord(rows, 20).slice(0, 3),
        [{ id: 20 }, { id: 1 }, { id: 2 }],
    );
});

test('keeps the existing order when the created record is absent', () => {
    const rows = [{ id: 1 }, { id: 2 }];

    assert.deepEqual(prioritizeCreatedRecord(rows, 3), rows);
});
