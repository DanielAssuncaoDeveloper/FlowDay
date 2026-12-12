namespace FlowDay.Agent.Llm;

public sealed record LlmMessage(
    string Role,
    string Content,
    string? ToolCallId = null,
    IReadOnlyList<LlmToolCall>? ToolCalls = null);

public sealed record LlmToolCall(string Id, string Name, string ArgumentsJson);

public sealed record LlmToolDefinition(string Name, string Description, string ParametersJson);

public sealed record LlmCompletion(string? Content, IReadOnlyList<LlmToolCall> ToolCalls);

/// <summary>
/// Cliente de completions com suporte a tool calls. O loop fica no Agent.
/// </summary>
public interface ILlmClient
{
    /// <summary>
    /// Uma chamada ao modelo. O loop fica no Agent.
    /// </summary>
    Task<LlmCompletion> CompleteAsync(
        IReadOnlyList<LlmMessage> messages,
        IReadOnlyList<LlmToolDefinition> tools,
        CancellationToken cancellationToken);
}
