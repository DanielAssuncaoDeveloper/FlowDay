namespace FlowDay.Agenda.Api.Appointments;

public sealed class Appointment
{
    public Guid Id { get; set; }

    public DateTimeOffset Start { get; set; }

    public DateTimeOffset End { get; set; }
}
