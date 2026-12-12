using FlowDay.Agent.Llm;

namespace FlowDay.Agent.Tests;

public sealed class FakeLlmClient : ILlmClient
{
    private int _index;

    public List<LlmCompletion> Script { get; set; } = [];

    public List<(IReadOnlyList<LlmMessage> Messages, IReadOnlyList<LlmToolDefinition> Tools)> Calls { get; } = [];

    public Exception? ThrowOnCall { get; set; }

    /// <summary>
    /// Devolve a próxima conclusão do script ou lança se configurado.
    /// </summary>
    public Task<LlmCompletion> CompleteAsync(
        IReadOnlyList<LlmMessage> messages,
        IReadOnlyList<LlmToolDefinition> tools,
        CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        Calls.Add((messages.ToArray(), tools.ToArray()));

        if (ThrowOnCall is not null)
        {
            throw ThrowOnCall;
        }

        if (_index >= Script.Count)
        {
            return Task.FromResult(new LlmCompletion("no more script", []));
        }

        return Task.FromResult(Script[_index++]);
    }
}
