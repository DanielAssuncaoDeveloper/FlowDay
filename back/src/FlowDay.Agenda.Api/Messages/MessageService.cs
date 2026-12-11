namespace FlowDay.Agenda.Api.Messages;

public enum SendMessageStatus
{
    Accepted,
    InvalidInput,
    UpstreamClientError,
    UpstreamUnavailable
}

public sealed record SendMessageResult(SendMessageStatus Status, SendMessageResponse? Response, string? Error)
{
    /// <summary>
    /// Resultado quando o WAHA aceitou o envio.
    /// </summary>
    public static SendMessageResult Accepted(SendMessageResponse response)
        => new(SendMessageStatus.Accepted, response, null);

    /// <summary>
    /// Resultado quando to ou text estão vazios.
    /// </summary>
    public static SendMessageResult InvalidInput(string error)
        => new(SendMessageStatus.InvalidInput, null, error);

    /// <summary>
    /// Resultado quando o WAHA recusou com 4xx.
    /// </summary>
    public static SendMessageResult UpstreamClientError(string error)
        => new(SendMessageStatus.UpstreamClientError, null, error);

    /// <summary>
    /// Resultado quando o WAHA falhou ou ficou indisponível.
    /// </summary>
    public static SendMessageResult UpstreamUnavailable(string error)
        => new(SendMessageStatus.UpstreamUnavailable, null, error);
}

public sealed class MessageService(IWahaClient wahaClient)
{
    /// <summary>
    /// Valida a entrada e encaminha o envio ao WAHA. Não usa banco.
    /// </summary>
    public async Task<SendMessageResult> SendAsync(string? to, string? text, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(to))
        {
            return SendMessageResult.InvalidInput("To is required.");
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return SendMessageResult.InvalidInput("Text is required.");
        }

        var result = await wahaClient.SendTextAsync(to.Trim(), text, cancellationToken);
        if (result.Succeeded)
        {
            return SendMessageResult.Accepted(new SendMessageResponse(result.MessageId));
        }

        if (result.StatusCode >= 500 || result.StatusCode == StatusCodes.Status503ServiceUnavailable)
        {
            return SendMessageResult.UpstreamUnavailable(result.Error ?? "WAHA is unavailable.");
        }

        if (result.StatusCode >= 400)
        {
            return SendMessageResult.UpstreamClientError(result.Error ?? "WAHA rejected the message.");
        }

        return SendMessageResult.UpstreamUnavailable(result.Error ?? "WAHA is unavailable.");
    }
}
