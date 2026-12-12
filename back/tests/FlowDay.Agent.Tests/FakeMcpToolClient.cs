using FlowDay.Agent.Mcp;

namespace FlowDay.Agent.Tests;

public sealed class FakeMcpToolClient : IMcpToolClient
{
    public List<McpToolDefinition> Tools { get; set; } =
    [
        new("appointments_list", "Lists appointments.", """{"type":"object","properties":{}}"""),
        new("appointments_create", "Creates an appointment.", """{"type":"object","properties":{}}"""),
        new("send_message", "Sends a WhatsApp message.", """{"type":"object","properties":{}}""")
    ];

    public bool ListToolsFails { get; set; }

    public List<(string Name, string ArgumentsJson)> Calls { get; } = [];

    public List<(string To, string Text)> SendCalls { get; } = [];

    public Func<string, string, McpToolCallResult>? CallHandler { get; set; }

    public McpToolCallResult DefaultResult { get; set; } = new(true, Content: """{"ok":true}""");

    public McpToolCallResult SendResult { get; set; } = new(true, Content: """{"ok":true}""");

    /// <summary>
    /// Devolve a lista configurada ou vazia em falha simulada.
    /// </summary>
    public Task<IReadOnlyList<McpToolDefinition>> ListToolsAsync(CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        IReadOnlyList<McpToolDefinition> tools = ListToolsFails ? [] : Tools;
        return Task.FromResult(tools);
    }

    /// <summary>
    /// Registra a chamada e devolve o resultado configurado.
    /// </summary>
    public Task<McpToolCallResult> CallToolAsync(
        string name,
        string argumentsJson,
        CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        Calls.Add((name, argumentsJson));

        if (string.Equals(name, "send_message", StringComparison.Ordinal))
        {
            var to = ReadJsonString(argumentsJson, "to") ?? string.Empty;
            var text = ReadJsonString(argumentsJson, "text") ?? string.Empty;
            SendCalls.Add((to, text));
            return Task.FromResult(SendResult);
        }

        if (CallHandler is not null)
        {
            return Task.FromResult(CallHandler(name, argumentsJson));
        }

        return Task.FromResult(DefaultResult);
    }

    /// <summary>
    /// Encaminha para CallToolAsync send_message.
    /// </summary>
    public Task<McpToolCallResult> SendMessageAsync(string to, string text, CancellationToken cancellationToken)
        => CallToolAsync(
            "send_message",
            System.Text.Json.JsonSerializer.Serialize(new { to, text }),
            cancellationToken);

    private static string? ReadJsonString(string json, string property)
    {
        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(json);
            if (document.RootElement.TryGetProperty(property, out var element) &&
                element.ValueKind == System.Text.Json.JsonValueKind.String)
            {
                return element.GetString();
            }
        }
        catch (System.Text.Json.JsonException)
        {
            // ignore
        }

        return null;
    }
}
