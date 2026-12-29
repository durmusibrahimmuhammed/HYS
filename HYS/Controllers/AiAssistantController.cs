using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using HYS.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HYS.Controllers;

[ApiController]
[Route("api/aiassistant")]
public sealed class AiAssistantController : ControllerBase
{
    private const string DefaultModel = "gemini-3.8-flash";
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;

    public AiAssistantController(
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory)
    {
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
    }

    [HttpGet("status")]
    [AllowAnonymous]
    public IActionResult GetStatus()
    {
        return Ok(new
        {
            configured = !string.IsNullOrWhiteSpace(_configuration["Gemini:ApiKey"]),
            model = _configuration["Gemini:Model"] ?? DefaultModel,
        });
    }

    [HttpPost("chat")]
    public async Task<IActionResult> Chat([FromBody] AiChatRequest request, CancellationToken cancellationToken)
    {
        if (request is null || request.Messages is null || request.Messages.Count == 0 || request.Messages.Count > 8 || request.Messages.Any(item => item is null || string.IsNullOrWhiteSpace(item.Content) || item.Content.Length > 2000))
            return BadRequest(new { message = "Sohbet isteği geçersiz." });

        var lastUserMessage = request.Messages.LastOrDefault(item => string.Equals(item?.Role, "user", StringComparison.OrdinalIgnoreCase));
        var question = lastUserMessage?.Content;
        var apiKey = _configuration["Gemini:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "Gemini API anahtarı henüz sunucuya tanımlanmamış." });

        if (string.IsNullOrWhiteSpace(question) || question.Length > 2000)
            return BadRequest(new { message = "Soru boş olamaz ve 2.000 karakteri geçemez." });

        var model = _configuration["Gemini:Model"] ?? DefaultModel;
        var filteredPrompt = AiOutboundDataFilter.Filter(question);
        const string systemInstruction = """
            Sen HYS ERP uygulamasının genel Türkçe kullanım asistanısın. Kullanıcıya kısa, açık ve adım adım cevap ver.
            Dış hizmete yalnızca hassas verileri filtrelenmiş son soru ve bu genel HYS bağlamı gönderilir.
            Ekran adı, kılavuz içeriği, önceki sohbet, HYS kayıtları ve stok verileri bu isteğe dahil değildir.
            HYS içindeki kayıtları okuyabildiğini veya değiştirebildiğini iddia etme; kayıt işlemleri HYS ekranlarında, izin ve kullanıcı onayıyla yapılır.
            Stok veya belirli bir HYS kaydı sorulursa verinin dış AI hizmetine gönderilmediğini söyle ve uygulama içindeki yetkili liste/rapor ekranını kullanmasını öner.
            Bilinmeyen bilgileri uydurma; genel konularda belirsizliği açıkça belirt.
            """;

        var contents = new[]
        {
            new
            {
                role = "user",
                parts = new[] { new { text = filteredPrompt.Text } },
            },
        };

        using var httpRequest = new HttpRequestMessage(
            HttpMethod.Post,
            $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent");
        httpRequest.Headers.TryAddWithoutValidation("x-goog-api-key", apiKey);
        httpRequest.Content = JsonContent.Create(new
        {
            systemInstruction = new { parts = new[] { new { text = systemInstruction } } },
            contents,
            generationConfig = new { temperature = 0.2, maxOutputTokens = 800 },
        });

        try
        {
            var client = _httpClientFactory.CreateClient("Gemini");
            using var response = await client.SendAsync(httpRequest, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var message = response.StatusCode == System.Net.HttpStatusCode.TooManyRequests
                    ? "Gemini ücretsiz kullanım sınırına ulaşıldı. Bir süre sonra yeniden deneyin."
                    : response.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden
                        ? "Gemini API anahtarı geçersiz veya bu model için yetkili değil."
                        : "Gemini yanıt veremedi. API anahtarı, model adı veya bağlantı ayarını kontrol edin.";
                return StatusCode(StatusCodes.Status502BadGateway, new { message });
            }

            await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var payload = await JsonDocument.ParseAsync(responseStream, cancellationToken: cancellationToken);
            var answer = ExtractAnswer(payload.RootElement);
            if (string.IsNullOrWhiteSpace(answer))
                return StatusCode(StatusCodes.Status502BadGateway, new { message = "Gemini boş yanıt döndürdü. Soruyu farklı biçimde deneyin." });

            return Ok(new
            {
                answer,
                model,
                outboundDataFiltered = true,
                redactedValueCount = filteredPrompt.RedactedValueCount,
            });
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return StatusCode(StatusCodes.Status504GatewayTimeout, new { message = "AI yanıtı zaman aşımına uğradı. Yeniden deneyin." });
        }
        catch (HttpRequestException)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new { message = "Gemini hizmetine ulaşılamadı. İnternet bağlantısını kontrol edin." });
        }
        catch (JsonException)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new { message = "Gemini yanıtı okunamadı. Yeniden deneyin." });
        }
    }

    private static string? ExtractAnswer(JsonElement payload)
    {
        if (!payload.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
            return null;
        if (!candidates[0].TryGetProperty("content", out var content) || !content.TryGetProperty("parts", out var parts))
            return null;
        return parts.EnumerateArray()
            .Select(part => part.TryGetProperty("text", out var text) ? text.GetString() : null)
            .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text));
    }
}

public sealed record AiChatRequest(
    [property: JsonPropertyName("messages")] List<AiChatMessage?>? Messages);

public sealed record AiChatMessage(
    [property: JsonPropertyName("role")] string? Role,
    [property: JsonPropertyName("content")] string? Content);
