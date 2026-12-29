using System.Net;
using System.Text;
using System.Text.Json;
using HYS.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HYS.Tests;

[TestClass]
public sealed class AiAssistantControllerTests
{
    [TestMethod]
    public async Task ChatSendsOnlyTheFilteredLatestQuestionAndGenericContextToGemini()
    {
        const string responseJson = """{"candidates":[{"content":{"parts":[{"text":"filtered response"}]}}]}""";
        var handler = new CapturingHandler(responseJson);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Gemini:ApiKey"] = "test-api-key",
                ["Gemini:Model"] = "test-model",
            })
            .Build();
        var controller = new AiAssistantController(configuration, new TestHttpClientFactory(new HttpClient(handler)));
        var request = new AiChatRequest(
            [
                new AiChatMessage("user", "OLD_PRIVATE_QUESTION"),
                new AiChatMessage("assistant", "OLD_PRIVATE_ANSWER"),
                new AiChatMessage("user", "Contact alice@example.com about MLZ-101 kodlu item; token=private-token"),
            ]);

        var result = await controller.Chat(request, CancellationToken.None);

        Assert.IsInstanceOfType<OkObjectResult>(result);
        using var outbound = JsonDocument.Parse(handler.RequestBody);
        var root = outbound.RootElement;
        var contents = root.GetProperty("contents");
        Assert.AreEqual(1, contents.GetArrayLength());
        var sentQuestion = contents[0].GetProperty("parts")[0].GetProperty("text").GetString()!;
        Assert.IsFalse(handler.RequestBody.Contains("OLD_PRIVATE_QUESTION", StringComparison.Ordinal));
        Assert.IsFalse(handler.RequestBody.Contains("OLD_PRIVATE_ANSWER", StringComparison.Ordinal));
        Assert.IsFalse(handler.RequestBody.Contains("alice@example.com", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(handler.RequestBody.Contains("MLZ-101", StringComparison.Ordinal));
        Assert.IsFalse(handler.RequestBody.Contains("private-token", StringComparison.Ordinal));
        Assert.IsFalse(root.TryGetProperty("tools", out _));
        StringAssert.Contains(sentQuestion, "[EPOSTA]");
        StringAssert.Contains(sentQuestion, "[HYS_KODU]");
        StringAssert.Contains(sentQuestion, "token=[MASKELENDI]");

        var responseBody = JsonSerializer.Serialize(((OkObjectResult)result).Value);
        using var response = JsonDocument.Parse(responseBody);
        Assert.IsTrue(response.RootElement.GetProperty("outboundDataFiltered").GetBoolean());
        Assert.IsTrue(response.RootElement.GetProperty("redactedValueCount").GetInt32() >= 3);
    }

    private sealed class TestHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class CapturingHandler(string responseJson) : HttpMessageHandler
    {
        public string RequestBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseJson, Encoding.UTF8, "application/json"),
            };
        }
    }
}
