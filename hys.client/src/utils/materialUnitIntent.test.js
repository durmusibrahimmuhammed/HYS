import assert from 'node:assert/strict';
import test from 'node:test';
import { parseMaterialUnitCreationCommand } from './materialUnitIntent.js';

test('parses a quoted unit code and Turkish name without sending it to AI chat', () => {
    assert.deepEqual(
        parseMaterialUnitCreationCommand('"CM" KODLU SANTİMETRE TANIMLI BİRİMİ EKLE'),
        {
            isCommand: true,
            action: { type: 'create_material_unit', code: 'CM', name: 'SANTİMETRE', status: 'pending' },
        },
    );
});

test('recognizes unit creation intent but does not guess missing code or name', () => {
    assert.deepEqual(
        parseMaterialUnitCreationCommand('Birim ekle'),
        { isCommand: true, action: null },
    );
});

test('does not intercept unrelated AI questions', () => {
    assert.deepEqual(
        parseMaterialUnitCreationCommand('Santimetre kaç milimetredir?'),
        { isCommand: false, action: null },
    );
});
