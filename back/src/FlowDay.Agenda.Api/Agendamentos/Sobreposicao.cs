using System.Linq.Expressions;

namespace FlowDay.Agenda.Api.Agendamentos;

public static class Sobreposicao
{
    public static Expression<Func<Agendamento, bool>> CruzaPeriodo(DateTimeOffset inicio, DateTimeOffset fim)
        => agendamento => agendamento.Inicio < fim && inicio < agendamento.Fim;
}
