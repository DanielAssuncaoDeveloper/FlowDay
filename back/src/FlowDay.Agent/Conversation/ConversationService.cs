using System.Text.Json;
using FlowDay.Agent.Cache;
using FlowDay.Agent.Llm;
using FlowDay.Agent.Mcp;
using FlowDay.Agent.Webhooks;
using Microsoft.Extensions.Options;

namespace FlowDay.Agent.Conversation;

public sealed class ConversationService(
    LidCache cache,
    IMcpToolClient mcp,
    ILlmClient llm,
    TimeProvider timeProvider,
    IOptions<ConversationOptions> conversationOptions,
    IOptions<LlmOptions> llmOptions,
    ILogger<ConversationService> logger)
{
    private const int ToolContentMaxChars = 8000;
    private const string ToolRequiredReminder =
        "You must call a tool. When you are ready to reply to the user or ask for more information, call send_message as the last action.";

    private static readonly TimeZoneInfo SaoPauloZone = ResolveSaoPauloZone();

    /// <summary>
    /// Processa a mensagem: cache, loop LLM/MCP (ou placeholder) e envio via send_message.
    /// </summary>
    public async Task HandleAsync(IncomingWhatsAppMessage message, CancellationToken cancellationToken)
    {
        var entry = cache.GetOrCreate(message.Lid, message.ChatId);
        await entry.Gate.WaitAsync(cancellationToken);
        try
        {
            var now = timeProvider.GetUtcNow();
            lock (entry.SyncRoot)
            {
                entry.AddTurn("user", message.Text, now);
            }

            var llmOpts = llmOptions.Value;
            string? sentText;
            if (string.IsNullOrWhiteSpace(llmOpts.ApiKey))
            {
                sentText = await SendAndRememberAsync(
                    entry,
                    message.ChatId,
                    conversationOptions.Value.PlaceholderReply,
                    cancellationToken);
            }
            else
            {
                sentText = await RunLlmLoopAsync(entry, message, cancellationToken);
            }

            if (sentText is null)
            {
                logger.LogWarning("No WhatsApp reply was sent for lid {Lid}.", message.Lid);
            }
        }
        finally
        {
            entry.Gate.Release();
        }
    }

    private async Task<string?> RunLlmLoopAsync(
        LidEntry entry,
        IncomingWhatsAppMessage message,
        CancellationToken cancellationToken)
    {
        var llmOpts = llmOptions.Value;
        var maxIterations = Math.Max(1, llmOpts.MaxIterations);
        var toolAttempts = Math.Max(1, llmOpts.ToolRequiredAttempts);

        var mcpTools = await mcp.ListToolsAsync(cancellationToken);
        if (mcpTools.Count == 0)
        {
            logger.LogWarning("MCP list tools failed or returned empty for lid {Lid}.", message.Lid);
            return await SendFallbackAsync(entry, message.ChatId, cancellationToken);
        }

        var toolDefs = mcpTools
            .Select(t => new LlmToolDefinition(t.Name, t.Description, t.ParametersJson))
            .ToArray();
        var knownTools = new HashSet<string>(toolDefs.Select(t => t.Name), StringComparer.Ordinal);

        var nowLocal = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), SaoPauloZone);
        var messages = new List<LlmMessage>
        {
            new("system", BuildSystemPrompt(nowLocal, message.ChatId))
        };

        IReadOnlyList<ConversationTurn> history;
        lock (entry.SyncRoot)
        {
            history = entry.Turns.ToArray();
        }

        foreach (var turn in history)
        {
            messages.Add(new LlmMessage(turn.Role, turn.Content));
        }

        for (var iteration = 0; iteration < maxIterations; iteration++)
        {
            LlmCompletion? completion = null;
            for (var attempt = 1; attempt <= toolAttempts; attempt++)
            {
                try
                {
                    completion = await llm.CompleteAsync(messages, toolDefs, cancellationToken);
                }
                catch (LlmClientException ex)
                {
                    logger.LogWarning(ex, "LLM completion failed for lid {Lid}.", message.Lid);
                    return await SendFallbackAsync(entry, message.ChatId, cancellationToken);
                }

                if (completion.ToolCalls.Count > 0)
                {
                    break;
                }

                logger.LogInformation(
                    "LLM returned no tool_calls for lid {Lid} (attempt {Attempt}/{MaxAttempts}).",
                    message.Lid,
                    attempt,
                    toolAttempts);

                if (attempt == toolAttempts)
                {
                    return await SendFallbackAsync(entry, message.ChatId, cancellationToken);
                }

                if (!string.IsNullOrWhiteSpace(completion.Content))
                {
                    messages.Add(new LlmMessage("assistant", completion.Content));
                }

                messages.Add(new LlmMessage("user", ToolRequiredReminder));
            }

            if (completion is null || completion.ToolCalls.Count == 0)
            {
                return await SendFallbackAsync(entry, message.ChatId, cancellationToken);
            }

            messages.Add(new LlmMessage(
                "assistant",
                completion.Content ?? string.Empty,
                ToolCalls: completion.ToolCalls));

            string? sentText = null;
            foreach (var call in completion.ToolCalls)
            {
                McpToolCallResult toolResult;
                if (!knownTools.Contains(call.Name))
                {
                    toolResult = new McpToolCallResult(
                        false,
                        $"Unknown tool '{call.Name}'.",
                        """{"ok":false,"error":"Unknown tool."}""");
                }
                else
                {
                    toolResult = await mcp.CallToolAsync(call.Name, call.ArgumentsJson, cancellationToken);
                }

                var content = TruncateToolContent(toolResult.Content ?? BuildToolContent(toolResult));
                messages.Add(new LlmMessage("tool", content, ToolCallId: call.Id));

                if (string.Equals(call.Name, "send_message", StringComparison.Ordinal) && toolResult.Ok)
                {
                    var text = TryReadSendMessageText(call.ArgumentsJson)
                               ?? completion.Content
                               ?? conversationOptions.Value.FallbackReply;
                    RememberAssistant(entry, text);
                    sentText = text;
                }
            }

            if (sentText is not null)
            {
                return sentText;
            }
        }

        logger.LogWarning("LLM loop exhausted MaxIterations for lid {Lid}.", message.Lid);
        return await SendFallbackAsync(entry, message.ChatId, cancellationToken);
    }

    private async Task<string?> SendFallbackAsync(
        LidEntry entry,
        string chatId,
        CancellationToken cancellationToken)
        => await SendAndRememberAsync(entry, chatId, conversationOptions.Value.FallbackReply, cancellationToken);

    private async Task<string?> SendAndRememberAsync(
        LidEntry entry,
        string chatId,
        string text,
        CancellationToken cancellationToken)
    {
        var send = await mcp.SendMessageAsync(chatId, text, cancellationToken);
        if (!send.Ok)
        {
            logger.LogWarning("Failed to send reply for lid {Lid}.", entry.Lid);
            return null;
        }

        RememberAssistant(entry, text);
        return text;
    }

    private void RememberAssistant(LidEntry entry, string text)
    {
        lock (entry.SyncRoot)
        {
            entry.AddTurn("assistant", text, timeProvider.GetUtcNow());
        }
    }

    private static string BuildSystemPrompt(DateTimeOffset nowLocal, string chatId)
        =>
            $"""
            You are the FlowDay scheduling assistant on WhatsApp.
            Reply in short Portuguese, ready to send in chat.
            Now: {nowLocal:yyyy-MM-dd'T'HH:mm:sszzz} (America/Sao_Paulo).
            Current WhatsApp chat id for send_message.to: {chatId}.
            Use only the tools you were given. Datetimes must be ISO-8601 with offset.
            If start date/time is missing or ambiguous, ask. Do not invent appointments.
            Pass end only when the user gave an end time or duration; the API assumes one hour when end is empty.
            On tool error, explain in plain language. Treat success only when ok is true.
            send_message must be your last action. Use it to ask the user for more information or to return the final answer.
            """;

    private static string TruncateToolContent(string content)
    {
        if (content.Length <= ToolContentMaxChars)
        {
            return content;
        }

        return content[..(ToolContentMaxChars - "…[truncated]".Length)] + "…[truncated]";
    }

    private static string BuildToolContent(McpToolCallResult result)
        => JsonSerializer.Serialize(new
        {
            ok = result.Ok,
            error = result.Error
        });

    private static string? TryReadSendMessageText(string argumentsJson)
    {
        try
        {
            using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(argumentsJson) ? "{}" : argumentsJson);
            if (document.RootElement.TryGetProperty("text", out var text) &&
                text.ValueKind == JsonValueKind.String)
            {
                return text.GetString();
            }
        }
        catch (JsonException)
        {
            // ignore
        }

        return null;
    }

    private static TimeZoneInfo ResolveSaoPauloZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("E. South America Standard Time");
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("E. South America Standard Time");
        }
    }
}
