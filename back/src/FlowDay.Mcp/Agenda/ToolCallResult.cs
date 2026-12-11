namespace FlowDay.Mcp.Agenda;

public sealed record ToolCallResult(bool Ok, int? Status = null, object? Data = null, string? Error = null)
{
    /// <summary>
    /// Resultado de sucesso com o corpo útil da API.
    /// </summary>
    public static ToolCallResult Success(int status, object? data) => new(true, status, data, null);

    /// <summary>
    /// Resultado de falha com status e mensagem.
    /// </summary>
    public static ToolCallResult Failure(int? status, string error) => new(false, status, null, error);
}
