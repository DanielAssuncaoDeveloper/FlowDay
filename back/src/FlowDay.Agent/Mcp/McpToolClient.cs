using System.Text.Json;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;

namespace FlowDay.Agent.Mcp;

public sealed class McpToolClient(IOptions<McpOptions> options) : IMcpToolClient
{
    /// <summary>
    /// Invoca a tool MCP send_message.
    /// </summary>
    public async Task<McpToolCallResult> SendMessageAsync(
        string to,
        string text,
        CancellationToken cancellationToken)
    {
        var url = options.Value.Url;
        if (string.IsNullOrWhiteSpace(url))
        {
            return new McpToolCallResult(false, "Mcp:Url is not configured.");
        }

        try
        {
            await using var transport = new HttpClientTransport(new HttpClientTransportOptions
            {
                Endpoint = new Uri(url),
                TransportMode = HttpTransportMode.StreamableHttp
            });

            await using var client = await McpClient.CreateAsync(transport, cancellationToken: cancellationToken);
            var result = await client.CallToolAsync(
                "send_message",
                new Dictionary<string, object?>
                {
                    ["to"] = to,
                    ["text"] = text
                },
                cancellationToken: cancellationToken);

            if (result.IsError == true)
            {
                return new McpToolCallResult(false, "MCP send_message returned an error.");
            }

            if (TryReadStructuredOk(result.StructuredContent) is false)
            {
                return new McpToolCallResult(false, "MCP send_message returned ok=false.");
            }

            return new McpToolCallResult(true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new McpToolCallResult(false, $"MCP send_message failed: {ex.Message}");
        }
    }

    private static bool? TryReadStructuredOk(JsonElement? structured)
    {
        if (structured is null || structured.Value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
        {
            return null;
        }

        if (structured.Value.TryGetProperty("ok", out var ok) &&
            (ok.ValueKind is JsonValueKind.True or JsonValueKind.False))
        {
            return ok.GetBoolean();
        }

        return null;
    }
}
