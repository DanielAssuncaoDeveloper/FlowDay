namespace FlowDay.Agenda.Api.Appointments;

public interface IAppointmentRepository
{
    /// <summary>
    /// Lista os agendamentos persistidos para o período informado.
    /// </summary>
    Task<IReadOnlyList<Appointment>> ListAsync(
        DateTimeOffset start,
        DateTimeOffset end,
        CancellationToken cancellationToken);

    /// <summary>
    /// Grava o agendamento.
    /// </summary>
    Task AddAsync(Appointment appointment, CancellationToken cancellationToken);
}
