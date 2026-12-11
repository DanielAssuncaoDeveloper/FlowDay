namespace FlowDay.Mcp.Agenda;

public interface IAgendaApiClient
{
    /// <summary>
    /// Lista agendamentos no intervalo informado.
    /// </summary>
    Task<ToolCallResult> ListAppointmentsAsync(string start, string end, CancellationToken cancellationToken);

    /// <summary>
    /// Cria um agendamento. Sem fim, a API aplica a duração padrão.
    /// </summary>
    Task<ToolCallResult> CreateAppointmentAsync(string start, string? end, CancellationToken cancellationToken);

    /// <summary>
    /// Envia mensagem de texto via API.
    /// </summary>
    Task<ToolCallResult> SendMessageAsync(string to, string text, CancellationToken cancellationToken);
}
