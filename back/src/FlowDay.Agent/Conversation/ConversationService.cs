using FlowDay.Agent.Cache;
using FlowDay.Agent.Mcp;
using FlowDay.Agent.Webhooks;
using Microsoft.Extensions.Options;

namespace FlowDay.Agent.Conversation;

public sealed class ConversationService(
    LidCache cache,
    IMcpToolClient mcp,
    TimeProvider timeProvider,
    IOptions<ConversationOptions> options,
    ILogger<ConversationService> logger)
{
    /// <summary>
    /// Processa a mensagem recebida: cache, placeholder e envio via MCP. Sem LLM.
    /// </summary>
    public async Task HandleAsync(IncomingWhatsAppMessage message, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var entry = cache.GetOrCreate(message.Lid, message.ChatId);
        lock (entry.SyncRoot)
        {
            entry.AddTurn("user", message.Text, now);
        }

        var reply = options.Value.PlaceholderReply;
        var send = await mcp.SendMessageAsync(message.ChatId, reply, cancellationToken);
        if (!send.Ok)
        {
            logger.LogWarning("Failed to send placeholder reply for lid {Lid}.", message.Lid);
            return;
        }

        lock (entry.SyncRoot)
        {
            entry.AddTurn("assistant", reply, timeProvider.GetUtcNow());
        }
    }
}
