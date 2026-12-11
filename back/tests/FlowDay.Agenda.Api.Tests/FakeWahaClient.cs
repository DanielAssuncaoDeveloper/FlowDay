using FlowDay.Agenda.Api.Messages;

namespace FlowDay.Agenda.Api.Tests;

public sealed class FakeWahaClient : IWahaClient
{
    public Queue<WahaSendTextResult> Results { get; } = new();

    public List<(string ChatId, string Text)> Calls { get; } = [];

    /// <summary>
    /// Registra a chamada e devolve o próximo resultado enfileirado.
    /// </summary>
    public Task<WahaSendTextResult> SendTextAsync(string chatId, string text, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        Calls.Add((chatId, text));
        if (Results.Count == 0)
        {
            throw new InvalidOperationException("No fake WAHA result was queued.");
        }

        return Task.FromResult(Results.Dequeue());
    }
}
