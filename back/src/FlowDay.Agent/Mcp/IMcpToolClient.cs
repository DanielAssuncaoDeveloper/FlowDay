namespace FlowDay.Agent.Mcp;

public sealed record McpToolDefinition(string Name, string Description, string ParametersJson);

public sealed record McpToolCallResult(bool Ok, string? Error = null, string? Content = null);

/// <summary>
/// Cliente das tools MCP usadas pelo Agent.
/// </summary>
public interface IMcpToolClient
{
    /// <summary>
    /// Lista as tools disponíveis no servidor MCP.
    /// </summary>
    Task<IReadOnlyList<McpToolDefinition>> ListToolsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Invoca uma tool MCP pelo nome com argumentos JSON.
    /// </summary>
    Task<McpToolCallResult> CallToolAsync(
        string name,
        string argumentsJson,
        CancellationToken cancellationToken);

    /// <summary>
    /// Invoca a tool MCP send_message.
    /// </summary>
    Task<McpToolCallResult> SendMessageAsync(string to, string text, CancellationToken cancellationToken);
}
