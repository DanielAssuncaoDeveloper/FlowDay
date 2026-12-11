namespace FlowDay.Agent.Mcp;

public sealed record McpToolCallResult(bool Ok, string? Error = null);

public interface IMcpToolClient
{
    /// <summary>
    /// Invoca a tool MCP send_message.
    /// </summary>
    Task<McpToolCallResult> SendMessageAsync(string to, string text, CancellationToken cancellationToken);
}
