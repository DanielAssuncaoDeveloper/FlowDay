namespace FlowDay.Agent.Llm;

/// <summary>
/// Falha de rede, timeout, status HTTP ou corpo inválido no cliente LLM.
/// </summary>
public sealed class LlmClientException : Exception
{
    public LlmClientException(string message)
        : base(message)
    {
    }

    public LlmClientException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
