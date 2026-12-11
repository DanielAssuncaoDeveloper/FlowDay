using Microsoft.EntityFrameworkCore;

namespace FlowDay.Agenda.Api.Agendamentos;

public sealed class AgendamentoRepositorio(AgendaDbContext db) : IAgendamentoRepositorio
{
    public async Task<IReadOnlyList<Agendamento>> ListarAsync(
        DateTimeOffset inicio,
        DateTimeOffset fim,
        CancellationToken cancellationToken)
    {
        return await db.Agendamentos
            .AsNoTracking()
            .Where(Sobreposicao.CruzaPeriodo(inicio, fim))
            .ToListAsync(cancellationToken);
    }

    public async Task AdicionarAsync(Agendamento agendamento, CancellationToken cancellationToken)
    {
        db.Agendamentos.Add(agendamento);
        await db.SaveChangesAsync(cancellationToken);
    }
}
