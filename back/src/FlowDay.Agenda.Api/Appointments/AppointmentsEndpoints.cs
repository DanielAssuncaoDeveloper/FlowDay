namespace FlowDay.Agenda.Api.Appointments;

public sealed record CreateAppointmentRequest(DateTimeOffset? Start, DateTimeOffset? End);

public static class AppointmentsEndpoints
{
    /// <summary>
    /// Registra a criação e a consulta de agendamentos.
    /// </summary>
    public static void MapAppointments(this WebApplication app)
    {
        app.MapPost("/appointments", CreateAsync);
        app.MapGet("/appointments", ListAsync);
    }

    /// <summary>
    /// Cria um agendamento. Responde 201 com o registro, 400 se o período for inválido e 409 no conflito.
    /// </summary>
    private static async Task<IResult> CreateAsync(
        CreateAppointmentRequest request,
        AppointmentService service,
        CancellationToken cancellationToken)
    {
        if (request.Start is null)
        {
            return Results.BadRequest(new { error = "Start is required." });
        }

        var result = await service.CreateAsync(request.Start.Value, request.End, cancellationToken);
        return result.Status switch
        {
            CreateAppointmentStatus.Created => Results.Created(
                $"/appointments/{result.Appointment!.Id}",
                result.Appointment),
            CreateAppointmentStatus.InvalidEnd => Results.BadRequest(new { error = "End must be after start." }),
            CreateAppointmentStatus.Conflict => Results.Conflict(new { error = "An appointment already exists in that time range." }),
            _ => throw new InvalidOperationException("Unknown create result.")
        };
    }

    /// <summary>
    /// Lista os agendamentos que cruzam o período informado, ordenados pelo início.
    /// </summary>
    private static async Task<IResult> ListAsync(
        DateTimeOffset? start,
        DateTimeOffset? end,
        AppointmentService service,
        CancellationToken cancellationToken)
    {
        if (start is null || end is null)
        {
            return Results.BadRequest(new { error = "Start and end are required." });
        }

        if (end <= start)
        {
            return Results.BadRequest(new { error = "End must be after start." });
        }

        var appointments = await service.ListAsync(start.Value, end.Value, cancellationToken);
        return Results.Ok(appointments);
    }
}
