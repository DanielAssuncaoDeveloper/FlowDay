using System.Text.Json;
using FlowDay.Agent.Webhooks;
using Xunit;

namespace FlowDay.Agent.Tests;

public sealed class WhatsAppWebhookParserTests
{
    /// <summary>
    /// Mensagem de texto válida é aceita com o from como @lid e chat id.
    /// </summary>
    [Fact]
    public void TryParse_TextMessage_ReturnsIncoming()
    {
        var payload = Deserialize(
            """
            {
              "event": "message",
              "payload": {
                "id": "msg-1",
                "from": "123@lid",
                "fromMe": false,
                "body": "Oi"
              }
            }
            """);

        var message = WhatsAppWebhookParser.TryParse(payload);

        Assert.NotNull(message);
        Assert.Equal("123@lid", message.Lid);
        Assert.Equal("123@lid", message.ChatId);
        Assert.Equal("Oi", message.Text);
        Assert.Equal("msg-1", message.MessageId);
    }

    /// <summary>
    /// Mensagens próprias, sem texto ou de status são ignoradas.
    /// </summary>
    [Theory]
    [InlineData("""{"event":"message","payload":{"from":"123@lid","fromMe":true,"body":"Oi"}}""")]
    [InlineData("""{"event":"message","payload":{"from":"123@lid","fromMe":false,"body":""}}""")]
    [InlineData("""{"event":"session.status","payload":{"from":"123@lid","fromMe":false,"body":"Oi"}}""")]
    [InlineData("""{"event":"message","payload":{"fromMe":false,"body":"Oi"}}""")]
    public void TryParse_Ignorable_ReturnsNull(string json)
    {
        var payload = Deserialize(json);
        Assert.Null(WhatsAppWebhookParser.TryParse(payload));
    }

    private static WhatsAppWebhookPayload Deserialize(string json)
        => JsonSerializer.Deserialize<WhatsAppWebhookPayload>(json)!;
}
