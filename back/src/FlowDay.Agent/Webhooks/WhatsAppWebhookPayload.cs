using System.Text.Json.Serialization;

namespace FlowDay.Agent.Webhooks;

public sealed class WhatsAppWebhookPayload
{
    [JsonPropertyName("event")]
    public string? Event { get; set; }

    [JsonPropertyName("payload")]
    public WhatsAppMessagePayload? Payload { get; set; }
}

public sealed class WhatsAppMessagePayload
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("from")]
    public string? From { get; set; }

    [JsonPropertyName("to")]
    public string? To { get; set; }

    [JsonPropertyName("body")]
    public string? Body { get; set; }

    [JsonPropertyName("fromMe")]
    public bool FromMe { get; set; }

    [JsonPropertyName("hasMedia")]
    public bool HasMedia { get; set; }
}

public sealed record IncomingWhatsAppMessage(string Lid, string ChatId, string Text, string? MessageId);
