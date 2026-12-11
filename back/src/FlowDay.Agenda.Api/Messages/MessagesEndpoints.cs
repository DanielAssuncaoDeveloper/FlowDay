using Microsoft.Extensions.Logging;

namespace FlowDay.Agenda.Api.Messages;

public sealed record SendMessageRequest(string? To, string? Text);

public sealed record SendMessageResponse(string? Id);

public static class MessagesEndpoints
{
    /// <summary>
    /// Registra o envio de mensagens via WAHA.
    /// </summary>
    public static void MapMessages(this WebApplication app)
    {
        app.MapPost("/messages", SendAsync);
    }

    /// <summary>
    /// Envia texto ao WhatsApp. Responde 202 no aceite, 400 na entrada inválida e 502/503 na falha do WAHA.
    /// </summary>
    private static async Task<IResult> SendAsync(
        SendMessageRequest request,
        MessageService service,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("FlowDay.Agenda.Api.Messages");
        var result = await service.SendAsync(request.To, request.Text, cancellationToken);

        return result.Status switch
        {
            SendMessageStatus.Accepted =>
                Results.Json(result.Response, statusCode: StatusCodes.Status202Accepted),
            SendMessageStatus.InvalidInput =>
                Results.BadRequest(new { error = result.Error }),
            SendMessageStatus.UpstreamClientError =>
                LogAndFail(logger, result.Error, StatusCodes.Status502BadGateway),
            SendMessageStatus.UpstreamUnavailable =>
                LogAndFail(logger, result.Error, StatusCodes.Status503ServiceUnavailable),
            _ => throw new InvalidOperationException("Unknown send result.")
        };
    }

    private static IResult LogAndFail(ILogger logger, string? error, int statusCode)
    {
        logger.LogWarning("Message send failed with status {StatusCode}.", statusCode);
        return Results.Json(new { error }, statusCode: statusCode);
    }
}
