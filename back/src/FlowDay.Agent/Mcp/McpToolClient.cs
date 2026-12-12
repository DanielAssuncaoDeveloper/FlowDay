using System.Text.Json;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace FlowDay.Agent.Mcp;

public sealed class McpToolClient(IOptions<McpOptions> options) : IMcpToolClient, IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly SemaphoreSlim _gate = new(1, 1);
    private HttpClientTransport? _transport;
    private McpClient? _client;
    private bool _disposed;

    /// <summary>
    /// Lista as tools disponíveis no servidor MCP.
    /// </summary>
    public async Task<IReadOnlyList<McpToolDefinition>> ListToolsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var client = await GetClientAsync(cancellationToken);
            var tools = await client.ListToolsAsync(cancellationToken: cancellationToken);
            return tools
                .Select(tool => new McpToolDefinition(
                    tool.Name,
                    tool.Description ?? string.Empty,
                    tool.JsonSchema.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null
                        ? """{"type":"object","properties":{}}"""
                        : tool.JsonSchema.GetRawText()))
                .ToArray();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return [];
        }
    }

    /// <summary>
    /// Invoca uma tool MCP pelo nome com argumentos JSON.
    /// </summary>
    public async Task<McpToolCallResult> CallToolAsync(
        string name,
        string argumentsJson,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return new McpToolCallResult(false, "Tool name is required.");
        }

        Dictionary<string, object?> arguments;
        try
        {
            arguments = ParseArguments(argumentsJson);
        }
        catch (JsonException ex)
        {
            return new McpToolCallResult(false, $"Invalid tool arguments JSON: {ex.Message}", BuildErrorContent(ex.Message));
        }

        try
        {
            var client = await GetClientAsync(cancellationToken);
            var result = await client.CallToolAsync(name, arguments, cancellationToken: cancellationToken);
            return MapResult(result);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new McpToolCallResult(false, $"MCP {name} failed: {ex.Message}", BuildErrorContent(ex.Message));
        }
    }

    /// <summary>
    /// Invoca a tool MCP send_message.
    /// </summary>
    public Task<McpToolCallResult> SendMessageAsync(
        string to,
        string text,
        CancellationToken cancellationToken)
    {
        var args = JsonSerializer.Serialize(new { to, text }, JsonOptions);
        return CallToolAsync("send_message", args, cancellationToken);
    }

    /// <summary>
    /// Encerra a sessão MCP reutilizada neste scope.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        await _gate.WaitAsync();
        try
        {
            if (_client is not null)
            {
                await _client.DisposeAsync();
                _client = null;
            }

            if (_transport is not null)
            {
                await _transport.DisposeAsync();
                _transport = null;
            }
        }
        finally
        {
            _gate.Release();
            _gate.Dispose();
        }
    }

    private async Task<McpClient> GetClientAsync(CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_client is not null)
            {
                return _client;
            }

            var url = options.Value.Url;
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new InvalidOperationException("Mcp:Url is not configured.");
            }

            _transport = new HttpClientTransport(new HttpClientTransportOptions
            {
                Endpoint = new Uri(url),
                TransportMode = HttpTransportMode.StreamableHttp
            });
            _client = await McpClient.CreateAsync(_transport, cancellationToken: cancellationToken);
            return _client;
        }
        finally
        {
            _gate.Release();
        }
    }

    private static Dictionary<string, object?> ParseArguments(string argumentsJson)
    {
        if (string.IsNullOrWhiteSpace(argumentsJson))
        {
            return new Dictionary<string, object?>();
        }

        using var document = JsonDocument.Parse(argumentsJson);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("Tool arguments must be a JSON object.");
        }

        var args = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var property in document.RootElement.EnumerateObject())
        {
            args[property.Name] = ConvertElement(property.Value);
        }

        return args;
    }

    private static object? ConvertElement(JsonElement element)
        => element.ValueKind switch
        {
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number when element.TryGetInt64(out var l) => l,
            JsonValueKind.Number => element.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null or JsonValueKind.Undefined => null,
            JsonValueKind.Array => element.EnumerateArray().Select(ConvertElement).ToArray(),
            JsonValueKind.Object => element.EnumerateObject()
                .ToDictionary(p => p.Name, p => ConvertElement(p.Value), StringComparer.Ordinal),
            _ => element.GetRawText()
        };

    private static McpToolCallResult MapResult(CallToolResult result)
    {
        var content = SerializeStructured(result.StructuredContent)
                      ?? SerializeFallbackContent(result);

        if (result.IsError == true)
        {
            return new McpToolCallResult(false, "MCP tool returned an error.", content);
        }

        if (TryReadStructuredOk(result.StructuredContent) is false)
        {
            return new McpToolCallResult(false, "MCP tool returned ok=false.", content);
        }

        if (TryReadStructuredOk(result.StructuredContent) is true)
        {
            return new McpToolCallResult(true, Content: content);
        }

        // Sem ok estruturado: trata conteúdo textual como sucesso se IsError não veio true.
        return new McpToolCallResult(true, Content: content);
    }

    private static string? SerializeStructured(JsonElement? structured)
    {
        if (structured is null || structured.Value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
        {
            return null;
        }

        return structured.Value.GetRawText();
    }

    private static string SerializeFallbackContent(CallToolResult result)
    {
        var text = string.Join(
            "\n",
            result.Content
                .Select(block => block switch
                {
                    TextContentBlock textBlock => textBlock.Text,
                    _ => string.Empty
                })
                .Where(static t => !string.IsNullOrWhiteSpace(t)));

        if (string.IsNullOrWhiteSpace(text))
        {
            return """{"ok":false,"error":"MCP tool returned empty content."}""";
        }

        return JsonSerializer.Serialize(new { ok = result.IsError != true, data = text }, JsonOptions);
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

    private static string BuildErrorContent(string error)
        => JsonSerializer.Serialize(new { ok = false, error }, JsonOptions);
}
