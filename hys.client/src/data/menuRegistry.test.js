import test from 'node:test';
import assert from 'node:assert/strict';
import {
    INVENTORY_OPERATION_TYPE_OPTIONS,
    MATERIAL_DEFINITION_SCREENS,
    MATERIAL_REPORT_SCREENS,
    MENU_TREE,
    resolveMenuLayout,
} from './menuRegistry.js';

test('Malzeme menu exposes the screenshot navigation labels', () => {
    const malzeme = MENU_TREE.find((group) => group.key === 'malzeme');
    assert.ok(malzeme);

    assert.deepEqual(
        malzeme.children
            .filter((child) => child.id)
            .map((child) => child.label),
        ['Malzeme Listesi', 'Malzeme Hareket Listesi']
    );

    const definitions = malzeme.children.find((child) => child.key === 'malzeme-tanimlar');
    assert.deepEqual(definitions.screens.map((screen) => screen.label), [
        '01 Ambar Listesi',
        '03 Kapsam Listesi',
        '04 Grup Listesi',
        '06 ÖzelKod Tanımları',
        '07 Reçete Listesi',
        '08 Malzeme Türü Listesi',
        '10 Birim Listesi',
        '11 Para Birim Listesi',
        '13 Malzeme Birim Fiyat Listesi',
    ]);
});

test('Inventory operation types include the existing warehouse transfer route', () => {
    assert.deepEqual(INVENTORY_OPERATION_TYPE_OPTIONS, [
        { key: 'stock-in', value: 1, label: '+ Stok Girişi' },
        { key: 'stock-out', value: 2, label: '- Stok Çıkışı' },
        { key: 'warehouse-transfer', value: 'warehouse-transfer', label: 'Depo Transferi' },
    ]);
});

test('Menu layout preference resolves top and side modes', () => {
    assert.equal(resolveMenuLayout({ menuLayout: 'top' }), 'top');
    assert.equal(resolveMenuLayout({ menuLayout: 'side' }), 'side');
    assert.equal(resolveMenuLayout(null), 'top');
});

test('Malzeme report navigation is present and only the Ambar screen is data-backed', () => {
    const malzeme = MENU_TREE.find((group) => group.key === 'malzeme');
    const reports = malzeme.children.find((child) => child.key === 'malzeme-raporlar');

    assert.deepEqual(reports.screens.map((screen) => screen.label), ['Malzeme Raporları']);
    assert.deepEqual(MATERIAL_REPORT_SCREENS.map((screen) => screen.ready), [false]);

    const warehouse = MATERIAL_DEFINITION_SCREENS.find((screen) => screen.id === 'warehouses');
    assert.equal(warehouse.ready, true);
    assert.equal(MATERIAL_DEFINITION_SCREENS.filter((screen) => screen.ready).length, 1);
});
