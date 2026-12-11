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
    /// Devolve os agendamentos guardados que cruzam o intervalo, ordenados pelo início.
    /// </summary>
    public Task<IReadOnlyList<Appointment>> ListAsync(
        DateTimeOffset start,
        DateTimeOffset end,
        CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        var crosses = Overlap.CrossesPeriod(start, end).Compile();
        IReadOnlyList<Appointment> appointments = _appointments
            .Where(crosses)
            .OrderBy(appointment => appointment.Start)
            .ToArray();
        return Task.FromResult(appointments);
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
