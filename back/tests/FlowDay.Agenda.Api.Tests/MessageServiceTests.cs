using FlowDay.Agenda.Api.Messages;
using Xunit;

namespace FlowDay.Agenda.Api.Tests;

public sealed class MessageServiceTests
{
    private readonly FakeWahaClient _waha = new();
    private readonly MessageService _service;

    /// <summary>
    /// Prepara o serviço com o client WAHA falso.
    /// </summary>
    public MessageServiceTests()
    {
        _service = new MessageService(_waha);
    }

    /// <summary>
    /// Envio válido é aceito e devolve o id do WAHA.
    /// </summary>
    [Fact]
    public async Task SendAsync_ValidInput_Accepts()
    {
        _waha.Results.Enqueue(new WahaSendTextResult(true, 201, "msg-1", null));

        var result = await _service.SendAsync("123@lid", "hello", CancellationToken.None);

        Assert.Equal(SendMessageStatus.Accepted, result.Status);
        Assert.NotNull(result.Response);
        Assert.Equal("msg-1", result.Response.Id);
        Assert.Equal(("123@lid", "hello"), Assert.Single(_waha.Calls));
    }

    /// <summary>
    /// To vazio é recusado sem chamar o WAHA.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SendAsync_EmptyTo_IsInvalid(string? to)
    {
        var result = await _service.SendAsync(to, "hello", CancellationToken.None);

        Assert.Equal(SendMessageStatus.InvalidInput, result.Status);
        Assert.Equal("To is required.", result.Error);
        Assert.Empty(_waha.Calls);
    }

    /// <summary>
    /// Text vazio é recusado sem chamar o WAHA.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SendAsync_EmptyText_IsInvalid(string? text)
    {
        var result = await _service.SendAsync("123@lid", text, CancellationToken.None);

        Assert.Equal(SendMessageStatus.InvalidInput, result.Status);
        Assert.Equal("Text is required.", result.Error);
        Assert.Empty(_waha.Calls);
    }

    /// <summary>
    /// Recusa 4xx do WAHA vira erro de upstream do cliente.
    /// </summary>
    [Fact]
    public async Task SendAsync_Waha4xx_IsUpstreamClientError()
    {
        _waha.Results.Enqueue(new WahaSendTextResult(false, 400, null, "WAHA rejected the message."));

        var result = await _service.SendAsync("123@lid", "hello", CancellationToken.None);

        Assert.Equal(SendMessageStatus.UpstreamClientError, result.Status);
        Assert.Equal("WAHA rejected the message.", result.Error);
    }

    /// <summary>
    /// Falha 5xx ou indisponibilidade do WAHA vira upstream unavailable.
    /// </summary>
    [Theory]
    [InlineData(500)]
    [InlineData(503)]
    public async Task SendAsync_Waha5xx_IsUpstreamUnavailable(int statusCode)
    {
        _waha.Results.Enqueue(new WahaSendTextResult(false, statusCode, null, "WAHA is unavailable."));

        var result = await _service.SendAsync("123@lid", "hello", CancellationToken.None);

        Assert.Equal(SendMessageStatus.UpstreamUnavailable, result.Status);
        Assert.Equal("WAHA is unavailable.", result.Error);
    }
}
