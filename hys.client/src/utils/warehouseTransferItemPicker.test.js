import test from 'node:test';
import assert from 'node:assert/strict';
import {
  buildWarehouseItemSearchUrl,
  createWarehouseTransferItemSelection,
  WAREHOUSE_ITEM_PAGE_SIZE,
} from './warehouseTransferItemPicker.js';

test('warehouse item requests include warehouse, search, page, and bounded page size', () => {
  const url = new URL(buildWarehouseItemSearchUrl('https://localhost/api/items/warehouse-stock', {
    warehouseId: 12,
    search: '  bolt ',
    page: 3,
  }));

  assert.equal(url.searchParams.get('warehouseId'), '12');
  assert.equal(url.searchParams.get('search'), 'bolt');
  assert.equal(url.searchParams.get('page'), '3');
  assert.equal(url.searchParams.get('pageSize'), String(WAREHOUSE_ITEM_PAGE_SIZE));
});

test('selecting a warehouse item fills the transfer item and keeps its displayed details', () => {
  const selection = createWarehouseTransferItemSelection({
    id: 42,
    code: 'BOLT-42',
    name: 'Anchor bolt',
    unit: 'Adet',
    currentStock: 8,
  });

  assert.equal(selection.itemId, '42');
  assert.deepEqual(selection.item, {
    id: 42,
    code: 'BOLT-42',
    name: 'Anchor bolt',
    unit: 'Adet',
    currentStock: 8,
  });
});
