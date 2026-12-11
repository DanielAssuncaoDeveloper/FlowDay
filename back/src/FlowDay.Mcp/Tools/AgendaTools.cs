using System.ComponentModel;
using FlowDay.Mcp.Agenda;
using ModelContextProtocol.Server;

namespace FlowDay.Mcp.Tools;

[McpServerToolType]
public sealed class AgendaTools(IAgendaApiClient agendaApi)
{
    /// <summary>
    /// Lista os agendamentos no intervalo via API.
    /// </summary>
    [McpServerTool(Name = "appointments_list", ReadOnly = true, UseStructuredContent = true)]
    [Description("Lists appointments that overlap the given ISO-8601 interval.")]
    public Task<ToolCallResult> AppointmentsList(
        [Description("Interval start in ISO-8601")] string start,
        [Description("Interval end in ISO-8601")] string end,
        CancellationToken cancellationToken)
        => agendaApi.ListAppointmentsAsync(start, end, cancellationToken);

    /// <summary>
    /// Cria um agendamento via API.
    /// </summary>
    [McpServerTool(Name = "appointments_create", UseStructuredContent = true)]
    [Description("Creates an appointment. When end is omitted, the API uses a one-hour duration.")]
    public Task<ToolCallResult> AppointmentsCreate(
        [Description("Appointment start in ISO-8601")] string start,
        [Description("Optional appointment end in ISO-8601")] string? end,
        CancellationToken cancellationToken)
        => agendaApi.CreateAppointmentAsync(start, end, cancellationToken);

    /// <summary>
    /// Envia mensagem de texto via API.
    /// </summary>
    [McpServerTool(Name = "send_message", UseStructuredContent = true)]
    [Description("Sends a WhatsApp text message through the Agenda API.")]
    public Task<ToolCallResult> SendMessage(
        [Description("WhatsApp chat id / @lid")] string to,
        [Description("Message text")] string text,
        CancellationToken cancellationToken)
        => agendaApi.SendMessageAsync(to, text, cancellationToken);
}
