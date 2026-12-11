using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace FlowDay.Agenda.Api.Messages;

public sealed class WahaClient(HttpClient httpClient, IOptions<WahaOptions> options) : IWahaClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Envia texto pelo WAHA para o chat informado.
    /// </summary>
    public async Task<WahaSendTextResult> SendTextAsync(
        string chatId,
        string text,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/sendText");
        request.Headers.TryAddWithoutValidation("X-Api-Key", settings.ApiKey);
        request.Content = JsonContent.Create(new WahaSendTextRequest(settings.Session, chatId, text));

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(request, cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new WahaSendTextResult(false, StatusCodes.Status503ServiceUnavailable, null, "WAHA request timed out.");
        }
        catch (HttpRequestException)
        {
            return new WahaSendTextResult(false, StatusCodes.Status503ServiceUnavailable, null, "WAHA is unavailable.");
        }

        using (response)
        {
            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<WahaSendTextResponse>(JsonOptions, cancellationToken);
                return new WahaSendTextResult(true, (int)response.StatusCode, body?.Id, null);
            }

            var status = (int)response.StatusCode;
            var error = status >= 500
                ? "WAHA failed to send the message."
                : "WAHA rejected the message.";
            return new WahaSendTextResult(false, status, null, error);
        }
    }

    private sealed record WahaSendTextRequest(
        [property: JsonPropertyName("session")] string Session,
        [property: JsonPropertyName("chatId")] string ChatId,
        [property: JsonPropertyName("text")] string Text);

    private sealed record WahaSendTextResponse(
        [property: JsonPropertyName("id")] string? Id);
}
