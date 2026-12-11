using FlowDay.Agent.Conversation;
using FlowDay.Agent.Webhooks;
using Microsoft.AspNetCore.Mvc;

namespace FlowDay.Agent.Controllers;

[ApiController]
[Route("webhooks/whatsapp")]
public sealed class WhatsAppWebhookController(
    ConversationService conversations,
    ILogger<WhatsAppWebhookController> logger) : ControllerBase
{
    /// <summary>
    /// Recebe eventos do WAHA. Sempre responde 200 para evitar retry storm.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Post(
        [FromBody] WhatsAppWebhookPayload? payload,
        CancellationToken cancellationToken)
    {
        try
        {
            var message = WhatsAppWebhookParser.TryParse(payload);
            if (message is null)
            {
                if (payload?.Event is "message" or "message.any" &&
                    payload.Payload is { FromMe: false, Body: not null and not "" } msg &&
                    string.IsNullOrWhiteSpace(msg.From))
                {
                    logger.LogWarning("Ignored WhatsApp webhook without lid.");
                }

                return Ok();
            }

            await conversations.HandleAsync(message, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error while processing WhatsApp webhook.");
        }

        return Ok();
    }
}
