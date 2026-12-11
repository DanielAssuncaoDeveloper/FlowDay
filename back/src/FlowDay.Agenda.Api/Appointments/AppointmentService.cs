namespace FlowDay.Agenda.Api.Appointments;

public enum CreateAppointmentStatus
{
    Created,
    InvalidEnd,
    Conflict
}

public sealed record CreateAppointmentResult(CreateAppointmentStatus Status, Appointment? Appointment)
{
    /// <summary>
    /// Resultado de um agendamento gravado.
    /// </summary>
    public static CreateAppointmentResult Created(Appointment appointment) => new(CreateAppointmentStatus.Created, appointment);

    /// <summary>
    /// Resultado quando o fim não é posterior ao início.
    /// </summary>
    public static CreateAppointmentResult InvalidEnd() => new(CreateAppointmentStatus.InvalidEnd, null);

    /// <summary>
    /// Resultado quando o horário cruza outro agendamento.
    /// </summary>
    public static CreateAppointmentResult Conflict() => new(CreateAppointmentStatus.Conflict, null);
}

public sealed class AppointmentService(IAppointmentRepository repository)
{
    /// <summary>
    /// Cria o agendamento. Sem fim, a duração é de uma hora. Recusa fim menor ou igual ao início e horário sobreposto.
    /// </summary>
    public async Task<CreateAppointmentResult> CreateAsync(
        DateTimeOffset start,
        DateTimeOffset? end,
        CancellationToken cancellationToken)
    {
        var effectiveEnd = end ?? start.AddHours(1);
        if (effectiveEnd <= start)
        {
            return CreateAppointmentResult.InvalidEnd();
        }

        var crossings = await CrossingsAsync(start, effectiveEnd, cancellationToken);
        if (crossings.Count > 0)
        {
            return CreateAppointmentResult.Conflict();
        }

        var appointment = new Appointment
        {
            Id = Guid.CreateVersion7(),
            Start = start,
            End = effectiveEnd
        };

        await repository.AddAsync(appointment, cancellationToken);
        return CreateAppointmentResult.Created(appointment);
    }

    /// <summary>
    /// Devolve os agendamentos que cruzam o período, ordenados pelo início.
    /// </summary>
    public async Task<IReadOnlyList<Appointment>> ListAsync(
        DateTimeOffset start,
        DateTimeOffset end,
        CancellationToken cancellationToken)
    {
        var crossings = await CrossingsAsync(start, end, cancellationToken);
        return crossings.OrderBy(appointment => appointment.Start).ToArray();
    }

    /// <summary>
    /// Filtra os agendamentos persistidos que cruzam o período.
    /// </summary>
    private async Task<IReadOnlyList<Appointment>> CrossingsAsync(
        DateTimeOffset start,
        DateTimeOffset end,
        CancellationToken cancellationToken)
    {
        var appointments = await repository.ListAsync(start, end, cancellationToken);
        var crosses = Overlap.CrossesPeriod(start, end).Compile();
        return appointments.Where(crosses).ToArray();
    }
}
