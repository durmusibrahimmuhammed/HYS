import test from 'node:test';
import assert from 'node:assert/strict';
import { localizeApiMessage } from './apiClient.js';

test('API English feedback is translated to Turkish user messages', () => {
    assert.equal(
        localizeApiMessage('Failed to fetch'),
        'HYS API bağlantısı kurulamadı. API projesinin çalıştığını kontrol edin.'
    );
    assert.equal(
        localizeApiMessage('Unauthorized'),
        'Oturum doğrulanamadı. Yeniden giriş yapın.'
    );
    assert.equal(
        localizeApiMessage('Forbidden'),
        'Bu işlem için yetkiniz bulunmuyor.'
    );
    assert.equal(
        localizeApiMessage('An error occurred while processing your request'),
        'İşlem sunucuda tamamlanamadı.'
    );
    assert.equal(
        localizeApiMessage('This is already Turkish', 'İşlem tamamlanamadı.'),
        'This is already Turkish'
    );
});
