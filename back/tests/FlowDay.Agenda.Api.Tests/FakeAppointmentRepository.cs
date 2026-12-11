using FlowDay.Agenda.Api.Appointments;

namespace FlowDay.Agenda.Api.Tests;

public sealed class FakeAppointmentRepository : IAppointmentRepository
{
    private readonly List<Appointment> _appointments = [];
    private readonly List<Appointment> _pending = [];

    public IReadOnlyList<Appointment> Appointments => _appointments;

    /// <summary>
    /// Inclui um agendamento já gravado, sem passar pela regra de criação.
    /// </summary>
    public void Store(Appointment appointment) => _appointments.Add(appointment);

    /// <summary>
    /// Devolve os agendamentos gravados que cruzam o intervalo, ordenados pelo início.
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
    /// Coloca o agendamento no rastreamento, sem gravar.
    /// </summary>
    public Task AddAsync(Appointment appointment, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        _pending.Add(appointment);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Grava o que está no rastreamento.
    /// </summary>
    public void Commit()
    {
        _appointments.AddRange(_pending);
        _pending.Clear();
    }

    /// <summary>
    /// Descarta o que está no rastreamento.
    /// </summary>
    public void Discard() => _pending.Clear();
}
