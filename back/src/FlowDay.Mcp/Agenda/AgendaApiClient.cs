using System.Net.Http.Json;
using System.Text.Json;

namespace FlowDay.Mcp.Agenda;

public sealed class AgendaApiClient(HttpClient httpClient) : IAgendaApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Lista agendamentos no intervalo informado.
    /// </summary>
    public Task<ToolCallResult> ListAppointmentsAsync(
        string start,
        string end,
        CancellationToken cancellationToken)
    {
        var path = $"/appointments?start={Uri.EscapeDataString(start)}&end={Uri.EscapeDataString(end)}";
        return SendAsync(HttpMethod.Get, path, body: null, cancellationToken);
    }

    /// <summary>
    /// Cria um agendamento. Sem fim, a API aplica a duração padrão.
    /// </summary>
    public Task<ToolCallResult> CreateAppointmentAsync(
        string start,
        string? end,
        CancellationToken cancellationToken)
    {
        object body = string.IsNullOrWhiteSpace(end)
            ? new { start }
            : new { start, end };
        return SendAsync(HttpMethod.Post, "/appointments", body, cancellationToken);
    }

    /// <summary>
    /// Envia mensagem de texto via API.
    /// </summary>
    public Task<ToolCallResult> SendMessageAsync(
        string to,
        string text,
        CancellationToken cancellationToken)
        => SendAsync(HttpMethod.Post, "/messages", new { to, text }, cancellationToken);

    private async Task<ToolCallResult> SendAsync(
        HttpMethod method,
        string path,
        object? body,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(request, cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return ToolCallResult.Failure(null, "Agenda API request timed out.");
        }
        catch (HttpRequestException ex)
        {
            return ToolCallResult.Failure(null, $"Agenda API is unavailable: {ex.Message}");
        }

        using (response)
        {
            var status = (int)response.StatusCode;
            var raw = await response.Content.ReadAsStringAsync(cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                object? data = null;
                if (!string.IsNullOrWhiteSpace(raw))
                {
                    data = JsonSerializer.Deserialize<JsonElement>(raw, JsonOptions);
                }

                return ToolCallResult.Success(status, data);
            }

            var error = TryReadError(raw) ?? $"Agenda API returned {status}.";
            return ToolCallResult.Failure(status, error);
        }
    }

    private static string? TryReadError(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(raw);
            if (document.RootElement.TryGetProperty("error", out var error) &&
                error.ValueKind == JsonValueKind.String)
            {
                return error.GetString();
            }
        }
        catch (JsonException)
        {
            // Keep the generic fallback.
        }

        return null;
    }
}
