using FlowDay.Agenda.Api.Appointments;

namespace FlowDay.Agenda.Api.Tests;

public sealed class FakeAppointmentRepository : IAppointmentRepository
{
    private readonly List<Appointment> _appointments = [];

    public IReadOnlyList<Appointment> Appointments => _appointments;

    /// <summary>
    /// Inclui um agendamento já montado, sem passar pela regra de criação.
    /// </summary>
    public void Store(Appointment appointment) => _appointments.Add(appointment);

    /// <summary>
    /// Devolve tudo o que foi guardado. O serviço aplica o filtro de cruzamento.
    /// </summary>
    public Task<IReadOnlyList<Appointment>> ListAsync(
        DateTimeOffset start,
        DateTimeOffset end,
        CancellationToken cancellationToken)
    {
        _ = (start, end, cancellationToken);
        return Task.FromResult<IReadOnlyList<Appointment>>(_appointments.ToArray());
    }

    /// <summary>
    /// Guarda o agendamento em memória.
    /// </summary>
    public Task AddAsync(Appointment appointment, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        Store(appointment);
        return Task.CompletedTask;
    }
}
