import test from 'node:test';
import assert from 'node:assert/strict';
import { calculateFinanceLineAmount, withSelectedItemUnit } from './financeMovementLine.js';

test('selecting a finance line item fills its defined unit', () => {
  const line = { itemId: '', unit: 'old unit' };
  assert.deepEqual(withSelectedItemUnit(line, 12, [{ id: 12, unit: 'Gr' }]), {
    itemId: '12',
    unit: 'Gr',
  });
});

test('clearing a finance line item clears its previous unit', () => {
  assert.deepEqual(withSelectedItemUnit(
    { itemId: '12', unit: 'Gr' },
    '',
    [{ id: 12, unit: 'Gr' }],
  ), { itemId: '', unit: '' });
});

test('finance line amounts apply legacy milyem rules by line kind and direction', () => {
  const common = { isCalculated: true, quantity: '2.5', unitPrice: '17', milyem: '0.9' };
  assert.equal(calculateFinanceLineAmount({ ...common, lineKind: 'financial' }), 42.5);
  assert.equal(calculateFinanceLineAmount({ ...common, lineKind: 'stock' }), 42.5);
  assert.equal(calculateFinanceLineAmount({ ...common, lineKind: 'labor' }), 38.25);
  assert.equal(calculateFinanceLineAmount({ ...common, lineKind: 'stone-issue', isCredit: true }), 38.25);
  assert.equal(calculateFinanceLineAmount({ ...common, lineKind: 'stone-issue', isCredit: false }), 42.5);
});

test('finance line amounts subtract stone weight before applying price and milyem', () => {
  assert.equal(calculateFinanceLineAmount({
    lineKind: 'labor',
    isCalculated: true,
    quantity: '10',
    unitPrice: '4',
    milyem: '0.9',
    stoneItemId: '5',
    stoneWeight: '2',
  }), 28.8);
});
