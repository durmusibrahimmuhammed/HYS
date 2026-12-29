import { normalizeTurkish } from './assistantIntentResolver.js';

export const parseMaterialUnitCreationCommand = (value) => {
    const text = String(value ?? '');
    const normalized = normalizeTurkish(text);
    const isCreation = /\bbirim\w*\b/u.test(normalized) && /\b(ekle|olustur|tanimla|kaydet)\b/u.test(normalized);
    if (!isCreation) return { isCommand: false, action: null };

    const match = normalized.match(/["“']?([\p{L}\p{N}][\p{L}\p{N}._/-]*)["”']?\s+kod(?:u|lu)(?:\s+ile)?\s+(.+?)\s+(?:tanimli\s+)?birim(?:i)?\s+(?:olustur|ekle|tanimla|kaydet)\b[.!?]*$/u);
    if (!match) return { isCommand: true, action: null };

    const codeOffset = match[0].indexOf(match[1]);
    const nameOffset = match[0].indexOf(match[2]);
    const code = text.slice(match.index + codeOffset, match.index + codeOffset + match[1].length).trim();
    const name = text.slice(match.index + nameOffset, match.index + nameOffset + match[2].length).trim();
    if (!code || !name || code.length > 30 || name.length > 100)
        return { isCommand: true, action: null };

    return {
        isCommand: true,
        action: { type: 'create_material_unit', code, name, status: 'pending' },
    };
};
