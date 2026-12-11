namespace FlowDay.Agenda.Api.Agendamentos;

public enum CriarAgendamentoStatus
{
    Criado,
    FimInvalido,
    Conflito
}

public sealed record CriarAgendamentoResultado(CriarAgendamentoStatus Status, Agendamento? Agendamento)
{
    public static CriarAgendamentoResultado Criado(Agendamento agendamento) => new(CriarAgendamentoStatus.Criado, agendamento);

    public static CriarAgendamentoResultado FimInvalido() => new(CriarAgendamentoStatus.FimInvalido, null);

    public static CriarAgendamentoResultado Conflito() => new(CriarAgendamentoStatus.Conflito, null);
}

public sealed class AgendamentoServico(IAgendamentoRepositorio repositorio)
{
    public async Task<CriarAgendamentoResultado> CriarAsync(
        DateTimeOffset inicio,
        DateTimeOffset? fim,
        CancellationToken cancellationToken)
    {
        var fimEfetivo = fim ?? inicio.AddHours(1);
        if (fimEfetivo <= inicio)
        {
            return CriarAgendamentoResultado.FimInvalido();
        }

        var cruzamentos = await CruzamentosAsync(inicio, fimEfetivo, cancellationToken);
        if (cruzamentos.Count > 0)
        {
            return CriarAgendamentoResultado.Conflito();
        }

        var agendamento = new Agendamento
        {
            Id = Guid.CreateVersion7(),
            Inicio = inicio,
            Fim = fimEfetivo
        };

        await repositorio.AdicionarAsync(agendamento, cancellationToken);
        return CriarAgendamentoResultado.Criado(agendamento);
    }

    public async Task<IReadOnlyList<Agendamento>> ListarAsync(
        DateTimeOffset inicio,
        DateTimeOffset fim,
        CancellationToken cancellationToken)
    {
        var cruzamentos = await CruzamentosAsync(inicio, fim, cancellationToken);
        return cruzamentos.OrderBy(agendamento => agendamento.Inicio).ToArray();
    }

    private async Task<IReadOnlyList<Agendamento>> CruzamentosAsync(
        DateTimeOffset inicio,
        DateTimeOffset fim,
        CancellationToken cancellationToken)
    {
        var agendamentos = await repositorio.ListarAsync(inicio, fim, cancellationToken);
        var cruza = Sobreposicao.CruzaPeriodo(inicio, fim).Compile();
        return agendamentos.Where(cruza).ToArray();
    }
}
