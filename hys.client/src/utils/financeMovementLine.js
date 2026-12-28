export function withSelectedItemUnit(line, itemId, items = []) {
  const item = items.find((candidate) => String(candidate.id) === String(itemId));
  return { ...line, itemId: String(itemId), unit: item?.unit || '' };
}

const numberValue = (value) => (value === '' || value == null ? 0 : Number(value));

export function calculateFinanceLineAmount(line) {
  if (!line.isCalculated) return numberValue(line.isCredit ? line.credit : line.debit);

  const quantity = numberValue(line.quantity);
  const unitPrice = numberValue(line.unitPrice);
  const stoneWeight = numberValue(line.stoneWeight);
  const netQuantity = quantity - (line.stoneItemId ? stoneWeight : 0);
  const milyem = numberValue(line.milyem || 1);
  let calculated;
  if (line.lineKind === 'labor' || (line.lineKind === 'stone-issue' && line.isCredit)) {
    calculated = netQuantity * unitPrice * milyem;
  } else {
    calculated = netQuantity * unitPrice;
  }
  return Math.round((calculated + Number.EPSILON) * 100) / 100;
}
