import assert from 'node:assert/strict';
import test from 'node:test';
import { filterWorkOrders } from './workOrderFilters.js';

const orders = [
    {
        number: 'WO-000101',
        title: 'Yağ bakım',
        description: 'Periyodik bakım',
        statusId: 1,
        typeId: 3,
        workTypeId: 5,
        priorityId: 7,
        requestedAtUtc: '2026-04-15T00:00:00.000Z',
        asset: {
            code: 'ARAC-01',
            name: 'Forklift',
            category: 'İş Makinesi',
            brand: 'Aksa',
            model: 'F10',
            plateNumber: '34ABC123',
        },
        status: { name: 'Açık' },
        type: { name: 'Bakım' },
        workType: { name: 'Periyodik' },
        priority: { name: 'Yüksek' },
    },
    {
        number: 'WO-000102',
        title: 'Elektrik arızası',
        statusId: 2,
        typeId: 4,
        workTypeId: 6,
        priorityId: 8,
        requestedAtUtc: '2026-04-16T00:00:00.000Z',
        asset: { code: 'ARAC-02', name: 'Jeneratör', category: 'Makine', brand: 'Beta', model: 'G20' },
        status: { name: 'Kapalı' },
        type: { name: 'Arıza' },
        workType: { name: 'Düzeltici' },
        priority: { name: 'Normal' },
    },
];

test('work-order filters combine status, asset details, and date range', () => {
    const result = filterWorkOrders(orders, {
        statusId: '1',
        assetCategory: 'iş makinesi',
        assetBrand: 'AKSA',
        assetModel: 'F10',
        requestedFrom: '2026-04-15',
        requestedTo: '2026-04-15',
    });

    assert.deepEqual(result.map((order) => order.number), ['WO-000101']);
});

test('work-order search covers description and vehicle identifiers', () => {
    assert.deepEqual(
        filterWorkOrders(orders, { search: '34abc123' }).map((order) => order.number),
        ['WO-000101']
    );
    assert.deepEqual(
        filterWorkOrders(orders, { search: 'elektrik arızası' }).map((order) => order.number),
        ['WO-000102']
    );
});
