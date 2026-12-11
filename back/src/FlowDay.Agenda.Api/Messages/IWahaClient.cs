namespace FlowDay.Agenda.Api.Messages;

public sealed record WahaSendTextResult(bool Succeeded, int StatusCode, string? MessageId, string? Error);

public interface IWahaClient
{
    /// <summary>
    /// Envia texto pelo WAHA para o chat informado.
    /// </summary>
    Task<WahaSendTextResult> SendTextAsync(string chatId, string text, CancellationToken cancellationToken);
}
