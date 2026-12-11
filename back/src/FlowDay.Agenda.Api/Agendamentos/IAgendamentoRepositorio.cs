namespace FlowDay.Agenda.Api.Agendamentos;

public interface IAgendamentoRepositorio
{
    Task<IReadOnlyList<Agendamento>> ListarAsync(
        DateTimeOffset inicio,
        DateTimeOffset fim,
        CancellationToken cancellationToken);

    Task AdicionarAsync(Agendamento agendamento, CancellationToken cancellationToken);
}
