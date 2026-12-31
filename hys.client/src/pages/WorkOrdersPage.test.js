import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';

test('work-order details expose materials, services, and personnel', () => {
    const source = fs.readFileSync(new URL('./WorkOrdersPage.jsx', import.meta.url), 'utf8');
    assert.match(source, /Kullanılan Malzemeler/);
    assert.match(source, /Hizmetler/);
    assert.match(source, /Çalışan Personel/);
    assert.match(source, /services/);
});

test('new work-order form defaults to the first active status', () => {
    const source = fs.readFileSync(new URL('./WorkOrdersPage.jsx', import.meta.url), 'utf8');
    assert.match(source, /const\s+defaultStatus\s*=\s*statuses\.find\(\(status\)\s*=>\s*status\.isActive\s*&&\s*status\.isDefault\)/);
});
