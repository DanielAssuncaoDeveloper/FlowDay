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

public sealed class AppointmentService(IAppointmentRepository repository, IUnitOfWork unitOfWork)
{
    /// <summary>
    /// Cria o agendamento na mesma transação da consulta de conflito. Sem fim, a duração é de uma hora.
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

        CreateAppointmentResult? result = null;
        await unitOfWork.ExecuteAsync(async transactionCancellation =>
        {
            var existing = await repository.ListAsync(start, effectiveEnd, transactionCancellation);
            if (existing.Count > 0)
            {
                result = CreateAppointmentResult.Conflict();
                return;
            }

            var appointment = new Appointment
            {
                Id = Guid.CreateVersion7(),
                Start = start,
                End = effectiveEnd
            };

            await repository.AddAsync(appointment, transactionCancellation);
            result = CreateAppointmentResult.Created(appointment);
        }, cancellationToken);

        return result ?? throw new InvalidOperationException("Create did not produce a result.");
    }

    /// <summary>
    /// Devolve os agendamentos do intervalo. Quem filtra é o repositório.
    /// </summary>
    public Task<IReadOnlyList<Appointment>> ListAsync(
        DateTimeOffset start,
        DateTimeOffset end,
        CancellationToken cancellationToken)
        => repository.ListAsync(start, end, cancellationToken);
}
