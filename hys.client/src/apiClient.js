const TOKEN_KEY = 'hys.accessToken';
const LOCAL_API_ORIGIN = 'https://localhost:7027';

export const getAccessToken = () => window.sessionStorage.getItem(TOKEN_KEY) || '';
export const setAccessToken = (token) => window.sessionStorage.setItem(TOKEN_KEY, token);
export const clearAccessToken = () => window.sessionStorage.removeItem(TOKEN_KEY);

function resolveApiInput(input) {
    if (!import.meta.env.DEV || typeof input !== 'string' || !input.startsWith(`${LOCAL_API_ORIGIN}/`)) {
        return input;
    }

    return `${window.location.origin}${input.slice(LOCAL_API_ORIGIN.length)}`;
}

export async function apiFetch(input, init = {}) {
    const headers = new Headers(init.headers || {});
    const token = getAccessToken();
    if (token) headers.set('Authorization', `Bearer ${token}`);

    const response = await window.fetch(resolveApiInput(input), { ...init, headers });
    if (response.status === 401 && token) {
        clearAccessToken();
        window.dispatchEvent(new CustomEvent('hys:session-expired'));
    }
    return response;
}

export function localizeApiMessage(message, fallbackMessage = 'İşlem tamamlanamadı.') {
    if (typeof message !== 'string') return fallbackMessage;
    const text = message.trim();
    if (!text) return fallbackMessage;

    try {
        const parsed = JSON.parse(text);
        if (typeof parsed === 'string') return localizeApiMessage(parsed, fallbackMessage);
        if (parsed?.message) return localizeApiMessage(parsed.message, fallbackMessage);
        if (parsed?.detail) return localizeApiMessage(parsed.detail, fallbackMessage);
        if (parsed?.title) return localizeApiMessage(parsed.title, fallbackMessage);
    } catch {
        // Plain-text API responses are handled below.
    }

    const normalized = text
        .toLocaleLowerCase('en-US')
        .replace(/<[^>]+>/g, ' ')
        .replace(/\s+/g, ' ')
        .trim();

    if (normalized === 'failed to fetch' || normalized.includes('networkerror') || normalized.includes('failed to load resource') || normalized.includes('typeerror: fetch')) {
        return 'HYS API bağlantısı kurulamadı. API projesinin çalıştığını kontrol edin.';
    }
    if (normalized.includes('unauthorized')) return 'Oturum doğrulanamadı. Yeniden giriş yapın.';
    if (normalized.includes('forbidden')) return 'Bu işlem için yetkiniz bulunmuyor.';
    if (normalized.includes('not found')) return 'İstenen kayıt bulunamadı.';
    if (normalized.includes('bad request')) return 'Gönderilen bilgiler geçersiz. Alanları kontrol edip tekrar deneyin.';
    if (normalized.includes('one or more validation errors occurred')) return 'Gönderilen bilgiler doğrulanamadı. Alanları kontrol edin.';
    if (normalized.includes('an error occurred while processing your request')) return 'İşlem sunucuda tamamlanamadı.';
    if (normalized.includes('internal server error')) return 'Sunucu işlemi tamamlayamadı.';
    if (normalized.includes('service unavailable')) return 'HYS API geçici olarak kullanılamıyor.';
    if (normalized.includes('gateway timeout') || normalized.includes('timeout')) return 'İşlem zaman aşımına uğradı. Tekrar deneyin.';
    if (/^error:\s*/i.test(text)) return text.replace(/^error:\s*/i, '');

    return text;
}

export async function readApiError(response, fallbackMessage) {
    const text = await response.text();
    return localizeApiMessage(text, fallbackMessage);
}

export function getApiErrorMessage(payload, fallbackMessage = 'İşlem tamamlanamadı.', statusCode) {
    let message = '';
    if (typeof payload === 'string') {
        message = localizeApiMessage(payload, fallbackMessage);
    } else if (payload && typeof payload === 'object') {
        const errors = payload.errors;
        if (errors && typeof errors === 'object') {
            const messages = Object.entries(errors).flatMap(([field, value]) => {
                const details = Array.isArray(value) ? value : [value];
                return details
                    .filter((detail) => typeof detail === 'string' && detail.trim())
                    .map((detail) => `${field === '$' ? '' : `${field}: `}${detail.trim()}`);
            });
            if (messages.length) message = localizeApiMessage(messages.join(' '), fallbackMessage);
        }

        if (!message) {
            for (const value of [payload.message, payload.detail, payload.title]) {
                if (typeof value === 'string' && value.trim()) {
                    message = localizeApiMessage(value, fallbackMessage);
                    if (message !== fallbackMessage) break;
                }
            }
        }
    }

    const traceId = payload?.traceId || payload?.extensions?.traceId;
    if (message && message !== fallbackMessage) {
        return statusCode
            ? `${message} (HTTP ${statusCode}${traceId ? `, izleme kodu: ${traceId}` : ''})`
            : message;
    }
    if (statusCode) {
        return `${fallbackMessage} API HTTP ${statusCode} yanıtı verdi; açıklama dönmedi.${traceId ? ` İzleme kodu: ${traceId}.` : ''}`;
    }
    return fallbackMessage;
}

export async function readApiJson(response, fallbackMessage) {
    const text = await response.text();
    if (!text) return null;

    try {
        return JSON.parse(text);
    } catch {
        throw new Error(localizeApiMessage(text, fallbackMessage));
    }
}
