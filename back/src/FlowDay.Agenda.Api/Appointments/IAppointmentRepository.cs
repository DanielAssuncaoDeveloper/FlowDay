namespace FlowDay.Agenda.Api.Appointments;

public interface IAppointmentRepository
{
    /// <summary>
    /// Lista os agendamentos que cruzam o intervalo, ordenados pelo início.
    /// </summary>
    Task<IReadOnlyList<Appointment>> ListAsync(
        DateTimeOffset start,
        DateTimeOffset end,
        CancellationToken cancellationToken);

    /// <summary>
    /// Inclui o agendamento no rastreamento. Quem grava é a unidade de trabalho.
    /// </summary>
    Task AddAsync(Appointment appointment, CancellationToken cancellationToken);
}
