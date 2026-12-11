namespace FlowDay.Agenda.Api.Agendamentos;

public sealed record CriarAgendamentoPedido(DateTimeOffset? Inicio, DateTimeOffset? Fim);

public static class AgendamentosEndpoints
{
    public static void MapAgendamentos(this WebApplication app)
    {
        app.MapPost("/agendamentos", CriarAsync);
        app.MapGet("/agendamentos", ListarAsync);
    }

    private static async Task<IResult> CriarAsync(
        CriarAgendamentoPedido pedido,
        AgendamentoServico servico,
        CancellationToken cancellationToken)
    {
        if (pedido.Inicio is null)
        {
            return Results.BadRequest(new { erro = "Início é obrigatório." });
        }

        var resultado = await servico.CriarAsync(pedido.Inicio.Value, pedido.Fim, cancellationToken);
        return resultado.Status switch
        {
            CriarAgendamentoStatus.Criado => Results.Created(
                $"/agendamentos/{resultado.Agendamento!.Id}",
                resultado.Agendamento),
            CriarAgendamentoStatus.FimInvalido => Results.BadRequest(new { erro = "Fim deve ser posterior ao início." }),
            CriarAgendamentoStatus.Conflito => Results.Conflict(new { erro = "Já existe um agendamento nesse horário." }),
            _ => throw new InvalidOperationException("Resultado de criação desconhecido.")
        };
    }

    private static async Task<IResult> ListarAsync(
        DateTimeOffset? inicio,
        DateTimeOffset? fim,
        AgendamentoServico servico,
        CancellationToken cancellationToken)
    {
        if (inicio is null || fim is null)
        {
            return Results.BadRequest(new { erro = "Início e fim são obrigatórios." });
        }

        if (fim <= inicio)
        {
            return Results.BadRequest(new { erro = "Fim deve ser posterior ao início." });
        }

        var agendamentos = await servico.ListarAsync(inicio.Value, fim.Value, cancellationToken);
        return Results.Ok(agendamentos);
    }
}
