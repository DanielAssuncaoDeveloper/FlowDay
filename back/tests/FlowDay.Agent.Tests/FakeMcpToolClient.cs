using FlowDay.Agent.Mcp;

namespace FlowDay.Agent.Tests;

public sealed class FakeMcpToolClient : IMcpToolClient
{
    public List<(string To, string Text)> Calls { get; } = [];

    public McpToolCallResult Result { get; set; } = new(true);

    /// <summary>
    /// Registra a chamada e devolve o resultado configurado.
    /// </summary>
    public Task<McpToolCallResult> SendMessageAsync(string to, string text, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        Calls.Add((to, text));
        return Task.FromResult(Result);
    }
}
