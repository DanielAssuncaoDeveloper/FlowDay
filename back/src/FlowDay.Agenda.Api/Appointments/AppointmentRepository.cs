using Microsoft.EntityFrameworkCore;

namespace FlowDay.Agenda.Api.Appointments;

public sealed class AppointmentRepository(AppointmentDbContext db) : IAppointmentRepository
{
    /// <summary>
    /// Busca no Postgres os agendamentos que cruzam o período.
    /// </summary>
    public async Task<IReadOnlyList<Appointment>> ListAsync(
        DateTimeOffset start,
        DateTimeOffset end,
        CancellationToken cancellationToken)
    {
        return await db.Appointments
            .AsNoTracking()
            .Where(Overlap.CrossesPeriod(start, end))
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Insere o agendamento e salva.
    /// </summary>
    public async Task AddAsync(Appointment appointment, CancellationToken cancellationToken)
    {
        db.Appointments.Add(appointment);
        await db.SaveChangesAsync(cancellationToken);
    }
}
