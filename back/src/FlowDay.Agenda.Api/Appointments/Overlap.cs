using System.Linq.Expressions;

namespace FlowDay.Agenda.Api.Appointments;

public static class Overlap
{
    /// <summary>
    /// Intervalo aberto no fim: horários que só se encostam não se cruzam.
    /// </summary>
    public static Expression<Func<Appointment, bool>> CrossesPeriod(DateTimeOffset start, DateTimeOffset end)
        => appointment => appointment.Start < end && start < appointment.End;
}
