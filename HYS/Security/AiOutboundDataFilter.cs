using System.Text.RegularExpressions;

namespace HYS.Security;

public sealed record FilteredAiPrompt(string Text, int RedactedValueCount);

public static class AiOutboundDataFilter
{
    private const RegexOptions Options = RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private const RegexOptions NameOptions = RegexOptions.Compiled | RegexOptions.CultureInvariant;

    private static readonly Regex SecretAssignment = new(
        """(?<label>\b(?:api[\s_-]?key|access[\s_-]?token|refresh[\s_-]?token|token|password|passwd|secret|parola|şifre|sifre)\b)\s*[:=]\s*(?:"[^"]*"|'[^']*'|[^\s,;]+)""",
        Options);
    private static readonly Regex LabeledPersonalData = new(
        """\b(?:ad\s+soyad|full\s+name|musteri\s+adi|müşteri\s+adı|teslim\s+alan|recipient(?:\s+name)?)\s*[:=]\s*[^,;\r\n]+""",
        Options);
    private static readonly Regex PersonalNameMention = new(
        """(?<prefix>(?i:\b(?:kullanici|kullanıcı|musteri|müşteri|personel|calisan|çalışan|teslim\s+alan|adına)\s+))(?<person>\p{Lu}[\p{L}'-]+(?:\s+\p{Lu}[\p{L}'-]+)+)(?=['’]|\b)""",
        NameOptions);
    private static readonly Regex BearerToken = new(@"\bBearer\s+[A-Za-z0-9._~+/\-=]+", Options);
    private static readonly Regex ProviderKey = new(@"\b(?:AIza[0-9A-Za-z_-]{20,}|sk-[A-Za-z0-9_-]{20,}|gh[pousr]_[A-Za-z0-9_]{20,})\b", Options);
    private static readonly Regex Email = new(@"\b[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}\b", Options);
    private static readonly Regex Iban = new(@"(?<![A-Z0-9])[A-Z]{2}\d{2}(?:[\s-]?[A-Z0-9]){11,30}(?![A-Z0-9])", Options);
    private static readonly Regex TurkishIdentityNumber = new(@"(?<!\d)[1-9]\d{10}(?!\d)", Options);
    private static readonly Regex PaymentCard = new(@"(?<!\d)(?:\d[ -]?){12,18}\d(?!\d)", Options);
    private static readonly Regex PhoneNumber = new(@"(?<!\d)(?:\+?90[\s().-]?)?(?:0[\s().-]?)?(?:5\d{2}|[2-4]\d{2})[\s().-]?\d{3}[\s.-]?\d{2}[\s.-]?\d{2}(?!\d)", Options);
    private static readonly Regex RecordIdBySuffix = new(
        """(?<id>["“']?[\p{L}\p{N}][\p{L}\p{N}._/-]{1,39}["”']?)\s+(?<label>kod(?:u|lu)\b)""",
        Options);
    private static readonly Regex RecordIdByLabel = new(
        """\b(?<label>kod(?:u)?|id|belge\s*(?:no|numarasi|numarası))\s*[:=]\s*(?<id>[\p{L}\p{N}][\p{L}\p{N}._/-]{1,39})""",
        Options);
    private static readonly Regex StockOrBusinessAmount = new(
        """(?<label>\b(?:stok|bakiye|miktar|quantity|price|fiyat|tutar)\b\s*(?:[:=]\s*|\s+))(?<value>-?\d+(?:[.,]\d+)?(?:\s*(?:adet|kg|gr|g|lt|l|mt|m))?)""",
        Options);

    public static FilteredAiPrompt Filter(string text)
    {
        var redactedValueCount = 0;
        var filtered = text;
        filtered = Redact(filtered, SecretAssignment, match => $"{match.Groups["label"].Value}=[MASKELENDI]", ref redactedValueCount);
        filtered = Redact(filtered, LabeledPersonalData, "[KISISEL_VERI]", ref redactedValueCount);
        filtered = Redact(filtered, PersonalNameMention, match => $"{match.Groups["prefix"].Value}[KISISEL_ISIM]", ref redactedValueCount);
        filtered = Redact(filtered, BearerToken, "[GIZLI_ANAHTAR]", ref redactedValueCount);
        filtered = Redact(filtered, ProviderKey, "[GIZLI_ANAHTAR]", ref redactedValueCount);
        filtered = Redact(filtered, Email, "[EPOSTA]", ref redactedValueCount);
        filtered = Redact(filtered, Iban, "[IBAN]", ref redactedValueCount);
        filtered = Redact(filtered, TurkishIdentityNumber, "[KIMLIK_NO]", ref redactedValueCount);
        filtered = Redact(filtered, PaymentCard, "[KART_NO]", ref redactedValueCount);
        filtered = Redact(filtered, PhoneNumber, "[TELEFON]", ref redactedValueCount);
        filtered = Redact(filtered, RecordIdBySuffix, match => $"[HYS_KODU] {match.Groups["label"].Value}", ref redactedValueCount);
        filtered = Redact(filtered, RecordIdByLabel, match => $"{match.Groups["label"].Value}=[HYS_KODU]", ref redactedValueCount);
        filtered = Redact(filtered, StockOrBusinessAmount, match => $"{match.Groups["label"].Value}[HYS_DEGERI]", ref redactedValueCount);
        return new FilteredAiPrompt(filtered, redactedValueCount);
    }

    private static string Redact(string text, Regex pattern, string replacement, ref int redactedValueCount) =>
        Redact(text, pattern, _ => replacement, ref redactedValueCount);

    private static string Redact(string text, Regex pattern, MatchEvaluator replacement, ref int redactedValueCount)
    {
        var matches = 0;
        var filtered = pattern.Replace(text, match =>
        {
            matches++;
            return replacement(match);
        });
        redactedValueCount += matches;
        return filtered;
    }
}
