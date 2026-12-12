using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace FlowDay.Agent.Llm;

public sealed class OpenAiChatLlmClient(
    HttpClient httpClient,
    IOptions<LlmOptions> options,
    ILogger<OpenAiChatLlmClient> logger) : ILlmClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>
    /// Envia uma completion OpenAI-compatível e devolve texto e tool calls.
    /// </summary>
    public async Task<LlmCompletion> CompleteAsync(
        IReadOnlyList<LlmMessage> messages,
        IReadOnlyList<LlmToolDefinition> tools,
        CancellationToken cancellationToken)
    {
        var opts = options.Value;
        if (string.IsNullOrWhiteSpace(opts.ApiKey))
        {
            throw new LlmClientException("Llm:ApiKey is not configured.");
        }

        if (string.IsNullOrWhiteSpace(opts.BaseUrl))
        {
            throw new LlmClientException("Llm:BaseUrl is not configured.");
        }

        var requestUri = BuildChatCompletionsUri(opts.BaseUrl);
        var body = new Dictionary<string, object?>
        {
            ["model"] = opts.Model,
            ["messages"] = messages.Select(ToRequestMessage).ToArray(),
            ["tool_choice"] = "auto"
        };

        if (tools.Count > 0)
        {
            body["tools"] = tools.Select(ToRequestTool).ToArray();
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", opts.ApiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(body, JsonOptions), Encoding.UTF8, "application/json");

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(request, cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("LLM chat/completions timed out.");
            throw new LlmClientException("LLM request timed out.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "LLM chat/completions network failure.");
            throw new LlmClientException("LLM request failed.", ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "LLM chat/completions returned status {StatusCode}.",
                    (int)response.StatusCode);
                throw new LlmClientException($"LLM request failed with status {(int)response.StatusCode}.");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            JsonDocument document;
            try
            {
                document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            }
            catch (JsonException ex)
            {
                logger.LogWarning(ex, "LLM chat/completions returned invalid JSON.");
                throw new LlmClientException("LLM response JSON is invalid.", ex);
            }

            using (document)
            {
                return ParseCompletion(document.RootElement);
            }
        }
    }

    private static Uri BuildChatCompletionsUri(string baseUrl)
    {
        var normalized = baseUrl.EndsWith('/') ? baseUrl : baseUrl + "/";
        return new Uri(new Uri(normalized), "chat/completions");
    }

    private static Dictionary<string, object?> ToRequestMessage(LlmMessage message)
    {
        var payload = new Dictionary<string, object?>
        {
            ["role"] = message.Role
        };

        if (message.Role == "tool")
        {
            payload["tool_call_id"] = message.ToolCallId;
            payload["content"] = message.Content;
            return payload;
        }

        if (message.ToolCalls is { Count: > 0 })
        {
            payload["tool_calls"] = message.ToolCalls.Select(call => new Dictionary<string, object?>
            {
                ["id"] = call.Id,
                ["type"] = "function",
                ["function"] = new Dictionary<string, object?>
                {
                    ["name"] = call.Name,
                    ["arguments"] = call.ArgumentsJson
                }
            }).ToArray();

            if (!string.IsNullOrEmpty(message.Content))
            {
                payload["content"] = message.Content;
            }

            return payload;
        }

        payload["content"] = message.Content;
        return payload;
    }

    private static Dictionary<string, object?> ToRequestTool(LlmToolDefinition tool)
    {
        JsonElement parameters;
        if (string.IsNullOrWhiteSpace(tool.ParametersJson))
        {
            parameters = JsonSerializer.SerializeToElement(new { type = "object", properties = new { } });
        }
        else
        {
            try
            {
                parameters = JsonSerializer.Deserialize<JsonElement>(tool.ParametersJson);
                if (parameters.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
                {
                    parameters = JsonSerializer.SerializeToElement(new { type = "object", properties = new { } });
                }
            }
            catch (JsonException)
            {
                parameters = JsonSerializer.SerializeToElement(new { type = "object", properties = new { } });
            }
        }

        return new Dictionary<string, object?>
        {
            ["type"] = "function",
            ["function"] = new Dictionary<string, object?>
            {
                ["name"] = tool.Name,
                ["description"] = tool.Description,
                ["parameters"] = parameters
            }
        };
    }

    private static LlmCompletion ParseCompletion(JsonElement root)
    {
        if (!root.TryGetProperty("choices", out var choices) ||
            choices.ValueKind != JsonValueKind.Array ||
            choices.GetArrayLength() == 0)
        {
            throw new LlmClientException("LLM response has no choices.");
        }

        var message = choices[0].GetProperty("message");
        string? content = null;
        if (message.TryGetProperty("content", out var contentElement) &&
            contentElement.ValueKind == JsonValueKind.String)
        {
            content = contentElement.GetString();
        }

        var toolCalls = new List<LlmToolCall>();
        if (message.TryGetProperty("tool_calls", out var toolCallsElement) &&
            toolCallsElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var call in toolCallsElement.EnumerateArray())
            {
                var id = call.TryGetProperty("id", out var idElement) ? idElement.GetString() ?? string.Empty : string.Empty;
                if (!call.TryGetProperty("function", out var function))
                {
                    continue;
                }

                var name = function.TryGetProperty("name", out var nameElement)
                    ? nameElement.GetString() ?? string.Empty
                    : string.Empty;
                var argumentsJson = NormalizeArguments(function);
                toolCalls.Add(new LlmToolCall(id, name, argumentsJson));
            }
        }

        return new LlmCompletion(content, toolCalls);
    }

    private static string NormalizeArguments(JsonElement function)
    {
        if (!function.TryGetProperty("arguments", out var arguments))
        {
            return "{}";
        }

        return arguments.ValueKind switch
        {
            JsonValueKind.String => arguments.GetString() ?? "{}",
            JsonValueKind.Object or JsonValueKind.Array => arguments.GetRawText(),
            JsonValueKind.Null or JsonValueKind.Undefined => "{}",
            _ => arguments.ToString()
        };
    }
}
