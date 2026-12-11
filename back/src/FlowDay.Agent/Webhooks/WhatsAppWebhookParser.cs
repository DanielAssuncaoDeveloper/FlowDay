namespace FlowDay.Agent.Webhooks;

public static class WhatsAppWebhookParser
{
    private static readonly HashSet<string> AcceptedEvents = new(StringComparer.OrdinalIgnoreCase)
    {
        "message",
        "message.any"
    };

    /// <summary>
    /// Interpreta o webhook do WAHA. Devolve null quando o evento deve ser ignorado.
    /// </summary>
    public static IncomingWhatsAppMessage? TryParse(WhatsAppWebhookPayload? payload)
    {
        if (payload is null)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(payload.Event) || !AcceptedEvents.Contains(payload.Event))
        {
            return null;
        }

        var message = payload.Payload;
        if (message is null || message.FromMe)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(message.Body))
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(message.From))
        {
            return null;
        }

        var lid = message.From.Trim();
        return new IncomingWhatsAppMessage(lid, lid, message.Body, message.Id);
    }
}
