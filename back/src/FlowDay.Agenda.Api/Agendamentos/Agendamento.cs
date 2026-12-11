namespace FlowDay.Agenda.Api.Agendamentos;

public sealed class Agendamento
{
    public Guid Id { get; set; }

    public DateTimeOffset Inicio { get; set; }

    public DateTimeOffset Fim { get; set; }
}
