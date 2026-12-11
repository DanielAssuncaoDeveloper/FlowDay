using System.Net;
using FlowDay.Mcp.Agenda;
using Xunit;

namespace FlowDay.Mcp.Tests;

public sealed class AgendaApiClientTests
{
    private readonly FakeHttpMessageHandler _handler = new();
    private readonly AgendaApiClient _client;

    /// <summary>
    /// Prepara o client com HTTP falso apontando para a API.
    /// </summary>
    public AgendaApiClientTests()
    {
        var http = new HttpClient(_handler) { BaseAddress = new Uri("http://agenda.test/") };
        _client = new AgendaApiClient(http);
    }

    /// <summary>
    /// Listagem bem-sucedida devolve ok com o corpo da API.
    /// </summary>
    [Fact]
    public async Task ListAppointments_Success_ReturnsOk()
    {
        _handler.Responses.Enqueue(FakeHttpMessageHandler.Json(
            HttpStatusCode.OK,
            """[{"id":"11111111-1111-1111-1111-111111111111","start":"2026-12-11T10:00:00-03:00","end":"2026-12-11T11:00:00-03:00"}]"""));

        var result = await _client.ListAppointmentsAsync(
            "2026-12-11T00:00:00-03:00",
            "2026-12-12T00:00:00-03:00",
            CancellationToken.None);

        Assert.True(result.Ok);
        Assert.Equal(200, result.Status);
        Assert.NotNull(result.Data);
        Assert.Null(result.Error);
        Assert.Equal(HttpMethod.Get, Assert.Single(_handler.Requests).Method);
    }

    /// <summary>
    /// Criação com 400 devolve erro estruturado.
    /// </summary>
    [Fact]
    public async Task CreateAppointment_BadRequest_ReturnsError()
    {
        _handler.Responses.Enqueue(FakeHttpMessageHandler.Json(
            HttpStatusCode.BadRequest,
            """{"error":"End must be after start."}"""));

        var result = await _client.CreateAppointmentAsync(
            "2026-12-11T10:00:00-03:00",
            "2026-12-11T09:00:00-03:00",
            CancellationToken.None);

        Assert.False(result.Ok);
        Assert.Equal(400, result.Status);
        Assert.Equal("End must be after start.", result.Error);
    }

    /// <summary>
    /// Conflito 409 devolve erro estruturado.
    /// </summary>
    [Fact]
    public async Task CreateAppointment_Conflict_ReturnsError()
    {
        _handler.Responses.Enqueue(FakeHttpMessageHandler.Json(
            HttpStatusCode.Conflict,
            """{"error":"An appointment already exists in that time range."}"""));

        var result = await _client.CreateAppointmentAsync(
            "2026-12-11T10:00:00-03:00",
            null,
            CancellationToken.None);

        Assert.False(result.Ok);
        Assert.Equal(409, result.Status);
        Assert.Equal("An appointment already exists in that time range.", result.Error);
    }

    /// <summary>
    /// Envio bem-sucedido devolve ok.
    /// </summary>
    [Fact]
    public async Task SendMessage_Success_ReturnsOk()
    {
        _handler.Responses.Enqueue(FakeHttpMessageHandler.Json(
            HttpStatusCode.Accepted,
            """{"id":"msg-1"}"""));

        var result = await _client.SendMessageAsync("123@lid", "hello", CancellationToken.None);

        Assert.True(result.Ok);
        Assert.Equal(202, result.Status);
        Assert.Null(result.Error);
        Assert.Equal(HttpMethod.Post, Assert.Single(_handler.Requests).Method);
        Assert.Equal("/messages", _handler.Requests[0].RequestUri!.AbsolutePath);
    }

    /// <summary>
    /// Falha de rede devolve erro sem status HTTP.
    /// </summary>
    [Fact]
    public async Task SendMessage_NetworkFailure_ReturnsError()
    {
        _handler.ExceptionToThrow = new HttpRequestException("connection refused");

        var result = await _client.SendMessageAsync("123@lid", "hello", CancellationToken.None);

        Assert.False(result.Ok);
        Assert.Null(result.Status);
        Assert.Contains("unavailable", result.Error, StringComparison.OrdinalIgnoreCase);
    }
}
