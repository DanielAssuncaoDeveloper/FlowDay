using FlowDay.Agenda.Api.Agendamentos;
using Xunit;

namespace FlowDay.Agenda.Api.Tests;

public sealed class AgendamentoServicoTestes
{
    private static readonly TimeSpan Fuso = TimeSpan.FromHours(-3);

    private readonly RepositorioAgendamentoFalso _repositorio = new();
    private readonly AgendamentoServico _servico;

    public AgendamentoServicoTestes()
    {
        _servico = new AgendamentoServico(_repositorio);
    }

    [Fact]
    public async Task SemFim_UsaDuracaoDeUmaHora()
    {
        var inicio = Horario(10, 0);

        var resultado = await _servico.CriarAsync(inicio, null, CancellationToken.None);

        Assert.Equal(CriarAgendamentoStatus.Criado, resultado.Status);
        Assert.NotNull(resultado.Agendamento);
        Assert.NotEqual(Guid.Empty, resultado.Agendamento.Id);
        Assert.Equal(inicio, resultado.Agendamento.Inicio);
        Assert.Equal(inicio.AddHours(1), resultado.Agendamento.Fim);
        Assert.Equal(resultado.Agendamento, Assert.Single(_repositorio.Agendamentos));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    public async Task FimMenorOuIgualAoInicio_ERecusado(int minutosDeDuracao)
    {
        var inicio = Horario(10, 0);

        var resultado = await _servico.CriarAsync(inicio, inicio.AddMinutes(minutosDeDuracao), CancellationToken.None);

        Assert.Equal(CriarAgendamentoStatus.FimInvalido, resultado.Status);
        Assert.Null(resultado.Agendamento);
        Assert.Empty(_repositorio.Agendamentos);
    }

    [Fact]
    public async Task BordasQueSeEncostam_NaoConflitam()
    {
        var inicio = Horario(10, 0);
        var existente = await _servico.CriarAsync(inicio, inicio.AddHours(1), CancellationToken.None);

        var antes = await _servico.CriarAsync(inicio.AddHours(-1), inicio, CancellationToken.None);
        var depois = await _servico.CriarAsync(inicio.AddHours(1), inicio.AddHours(2), CancellationToken.None);

        Assert.Equal(CriarAgendamentoStatus.Criado, existente.Status);
        Assert.Equal(CriarAgendamentoStatus.Criado, antes.Status);
        Assert.Equal(CriarAgendamentoStatus.Criado, depois.Status);
        Assert.Equal(3, _repositorio.Agendamentos.Count);
    }

    [Fact]
    public async Task Sobreposicao_Conflita()
    {
        var inicio = Horario(10, 0);
        await _servico.CriarAsync(inicio, inicio.AddHours(1), CancellationToken.None);

        var entraPeloComeco = await _servico.CriarAsync(
            inicio.AddMinutes(-30),
            inicio.AddMinutes(30),
            CancellationToken.None);
        var entraPeloFim = await _servico.CriarAsync(
            inicio.AddMinutes(30),
            inicio.AddHours(1),
            CancellationToken.None);

        Assert.Equal(CriarAgendamentoStatus.Conflito, entraPeloComeco.Status);
        Assert.Null(entraPeloComeco.Agendamento);
        Assert.Equal(CriarAgendamentoStatus.Conflito, entraPeloFim.Status);
        Assert.Null(entraPeloFim.Agendamento);
        Assert.Single(_repositorio.Agendamentos);
    }

    [Fact]
    public async Task Consulta_DevolveSomenteQuemCruzaOPeriodo_OrdenadoPorInicio()
    {
        var consultaInicio = Horario(10, 0);
        var consultaFim = Horario(12, 0);
        Guardar(Horario(11, 30), Horario(12, 30));
        Guardar(Horario(9, 30), Horario(10, 30));
        Guardar(Horario(12, 0), Horario(13, 0));
        Guardar(Horario(10, 30), Horario(11, 30));
        Guardar(Horario(9, 0), Horario(10, 0));
        Guardar(Horario(8, 0), Horario(9, 0));
        Guardar(Horario(7, 0), Horario(15, 0));

        var resultado = await _servico.ListarAsync(consultaInicio, consultaFim, CancellationToken.None);

        Assert.Equal(
            [
                Horario(7, 0),
                Horario(9, 30),
                Horario(10, 30),
                Horario(11, 30)
            ],
            resultado.Select(agendamento => agendamento.Inicio).ToArray());
        Assert.Equal(
            [
                Horario(15, 0),
                Horario(10, 30),
                Horario(11, 30),
                Horario(12, 30)
            ],
            resultado.Select(agendamento => agendamento.Fim).ToArray());
    }

    private void Guardar(DateTimeOffset inicio, DateTimeOffset fim)
    {
        _repositorio.Guardar(new Agendamento
        {
            Id = Guid.CreateVersion7(),
            Inicio = inicio,
            Fim = fim
        });
    }

    private static DateTimeOffset Horario(int hora, int minuto)
        => new(2026, 12, 10, hora, minuto, 0, Fuso);
}
