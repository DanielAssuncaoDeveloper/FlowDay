using FlowDay.Agent.Conversation;
using FlowDay.Agent.Webhooks;
using Microsoft.AspNetCore.Mvc;

namespace FlowDay.Agent.Controllers;

[ApiController]
[Route("webhooks/whatsapp")]
public sealed class WhatsAppWebhookController(
    IServiceScopeFactory scopeFactory,
    MessageIdDedup messageIdDedup,
    ILogger<WhatsAppWebhookController> logger) : ControllerBase
{
    /// <summary>
    /// Recebe eventos do WAHA. Responde 200 na hora e processa em background.
    /// </summary>
    [HttpPost]
    public IActionResult Post([FromBody] WhatsAppWebhookPayload? payload)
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

            if (!messageIdDedup.TryMark(message.MessageId))
            {
                logger.LogInformation(
                    "Ignored duplicate WhatsApp message id for lid {Lid}.",
                    message.Lid);
                return Ok();
            }

            _ = ProcessInBackgroundAsync(message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error while accepting WhatsApp webhook.");
        }

        return Ok();
    }

    private async Task ProcessInBackgroundAsync(IncomingWhatsAppMessage message)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var conversations = scope.ServiceProvider.GetRequiredService<ConversationService>();
            await conversations.HandleAsync(message, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error while processing WhatsApp message for lid {Lid}.", message.Lid);
        }
    }
}
