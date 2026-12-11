namespace FlowDay.Agent.Llm;

/// <summary>
/// Extensão futura para o loop com LLM. Sem implementação nesta issue.
/// </summary>
public interface ILlmClient
{
    /// <summary>
    /// Gera a próxima resposta a partir do histórico. Não usado nesta entrega.
    /// </summary>
    Task<string> CompleteAsync(IReadOnlyList<(string Role, string Content)> turns, CancellationToken cancellationToken);
}
