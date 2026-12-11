using FlowDay.Agenda.Api.Agendamentos;

namespace FlowDay.Agenda.Api.Tests;

public sealed class RepositorioAgendamentoFalso : IAgendamentoRepositorio
{
    private readonly List<Agendamento> _agendamentos = [];

    public IReadOnlyList<Agendamento> Agendamentos => _agendamentos;

    public void Guardar(Agendamento agendamento) => _agendamentos.Add(agendamento);

    public Task<IReadOnlyList<Agendamento>> ListarAsync(
        DateTimeOffset inicio,
        DateTimeOffset fim,
        CancellationToken cancellationToken)
    {
        // O serviço aplica a regra de cruzamento. O falso só devolve o que foi guardado.
        _ = (inicio, fim, cancellationToken);
        return Task.FromResult<IReadOnlyList<Agendamento>>(_agendamentos.ToArray());
    }

    public Task AdicionarAsync(Agendamento agendamento, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        Guardar(agendamento);
        return Task.CompletedTask;
    }
}
