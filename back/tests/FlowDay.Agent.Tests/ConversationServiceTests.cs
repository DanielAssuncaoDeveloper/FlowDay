using FlowDay.Agent.Cache;
using FlowDay.Agent.Conversation;
using FlowDay.Agent.Llm;
using FlowDay.Agent.Webhooks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace FlowDay.Agent.Tests;

public sealed class ConversationServiceTests
{
    /// <summary>
    /// O fluxo termina tentando send_message com o placeholder e grava o histórico.
    /// </summary>
    [Fact]
    public async Task HandleAsync_SendsPlaceholderViaMcp()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.Parse("2026-12-11T12:00:00-03:00"));
        var cache = new LidCache(clock);
        var mcp = new FakeMcpToolClient();
        var service = new ConversationService(
            cache,
            mcp,
            clock,
            Options.Create(new ConversationOptions()),
            NullLogger<ConversationService>.Instance);

        await service.HandleAsync(
            new IncomingWhatsAppMessage("123@lid", "123@lid", "Oi", "msg-1"),
            CancellationToken.None);

        Assert.Equal(("123@lid", "Recebi sua mensagem."), Assert.Single(mcp.Calls));
        var entry = cache.TryGet("123@lid");
        Assert.NotNull(entry);
        Assert.Equal(2, entry.Turns.Count);
        Assert.Equal("user", entry.Turns[0].Role);
        Assert.Equal("assistant", entry.Turns[1].Role);
    }

    /// <summary>
    /// Falha no MCP não inventa sucesso nem grava a resposta do assistente.
    /// </summary>
    [Fact]
    public async Task HandleAsync_McpFailure_DoesNotStoreAssistantTurn()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.Parse("2026-12-11T12:00:00-03:00"));
        var cache = new LidCache(clock);
        var mcp = new FakeMcpToolClient { Result = new(false, "down") };
        var service = new ConversationService(
            cache,
            mcp,
            clock,
            Options.Create(new ConversationOptions()),
            NullLogger<ConversationService>.Instance);

        await service.HandleAsync(
            new IncomingWhatsAppMessage("123@lid", "123@lid", "Oi", "msg-1"),
            CancellationToken.None);

        Assert.Single(mcp.Calls);
        var entry = cache.TryGet("123@lid");
        Assert.NotNull(entry);
        Assert.Single(entry.Turns);
        Assert.Equal("user", entry.Turns[0].Role);
    }

    /// <summary>
    /// Não há implementação de LLM referenciada pelo fluxo.
    /// </summary>
    [Fact]
    public void LlmClient_IsExtensionOnly()
    {
        Assert.True(typeof(ILlmClient).IsInterface);
        Assert.Null(typeof(ILlmClient).Assembly.GetType("FlowDay.Agent.Llm.OpenAiLlmClient"));
    }
}
