using FlowDay.Agent.Cache;
using FlowDay.Agent.Conversation;
using FlowDay.Agent.Llm;
using FlowDay.Agent.Mcp;
using FlowDay.Agent.Webhooks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace FlowDay.Agent.Tests;

public sealed class ConversationServiceTests
{
    /// <summary>
    /// Sem ApiKey usa placeholder, não chama a LLM e grava o histórico.
    /// </summary>
    [Fact]
    public async Task HandleAsync_WithoutApiKey_SendsPlaceholderAndSkipsLlm()
    {
        var (service, cache, mcp, llm) = CreateSut(apiKey: "");

        await service.HandleAsync(
            new IncomingWhatsAppMessage("123@lid", "123@lid", "Oi", "msg-1"),
            CancellationToken.None);

        Assert.Empty(llm.Calls);
        Assert.Equal(("123@lid", "Recebi sua mensagem."), Assert.Single(mcp.SendCalls));
        var entry = cache.TryGet("123@lid");
        Assert.NotNull(entry);
        Assert.Equal(2, entry.Turns.Count);
        Assert.Equal("user", entry.Turns[0].Role);
        Assert.Equal("assistant", entry.Turns[1].Role);
        Assert.Equal("Recebi sua mensagem.", entry.Turns[1].Content);
    }

    /// <summary>
    /// Falha no send_message não grava o turno assistant.
    /// </summary>
    [Fact]
    public async Task HandleAsync_SendFailure_DoesNotStoreAssistantTurn()
    {
        var (service, cache, mcp, _) = CreateSut(apiKey: "");
        mcp.SendResult = new(false, "down");

        await service.HandleAsync(
            new IncomingWhatsAppMessage("123@lid", "123@lid", "Oi", "msg-1"),
            CancellationToken.None);

        Assert.Single(mcp.SendCalls);
        var entry = cache.TryGet("123@lid");
        Assert.NotNull(entry);
        Assert.Single(entry.Turns);
        Assert.Equal("user", entry.Turns[0].Role);
    }

    /// <summary>
    /// Script list depois send_message: ordem MCP e cache só com o texto enviado.
    /// </summary>
    [Fact]
    public async Task HandleAsync_ListThenSend_StoresFinalSendText()
    {
        var (service, cache, mcp, llm) = CreateSut(apiKey: "test-key");
        llm.Script =
        [
            new LlmCompletion(null, [new LlmToolCall("c1", "appointments_list", """{"start":"a","end":"b"}""")]),
            new LlmCompletion(null, [new LlmToolCall("c2", "send_message", """{"to":"123@lid","text":"Amanhã livre."}""")])
        ];
        mcp.CallHandler = (_, _) => new McpToolCallResult(true, Content: """{"ok":true,"data":[]}""");

        await service.HandleAsync(
            new IncomingWhatsAppMessage("123@lid", "123@lid", "o que tenho amanhã?", "msg-1"),
            CancellationToken.None);

        Assert.Equal(["appointments_list", "send_message"], mcp.Calls.Select(c => c.Name).ToArray());
        Assert.Equal("Amanhã livre.", Assert.Single(mcp.SendCalls).Text);
        var entry = cache.TryGet("123@lid");
        Assert.NotNull(entry);
        Assert.Equal(2, entry.Turns.Count);
        Assert.Equal("Amanhã livre.", entry.Turns[1].Content);
        Assert.Contains(llm.Calls[0].Tools, t => t.Name == "send_message");
    }

    /// <summary>
    /// Duas tools na mesma conclusão rodam em sequência.
    /// </summary>
    [Fact]
    public async Task HandleAsync_TwoToolsInOneCompletion_RunInSequence()
    {
        var (service, _, mcp, llm) = CreateSut(apiKey: "test-key");
        llm.Script =
        [
            new LlmCompletion(null,
            [
                new LlmToolCall("c1", "appointments_list", """{"start":"a","end":"b"}"""),
                new LlmToolCall("c2", "send_message", """{"to":"123@lid","text":"ok"}""")
            ])
        ];
        mcp.CallHandler = (_, _) => new McpToolCallResult(true, Content: """{"ok":true}""");

        await service.HandleAsync(
            new IncomingWhatsAppMessage("123@lid", "123@lid", "lista", "msg-1"),
            CancellationToken.None);

        Assert.Equal(["appointments_list", "send_message"], mcp.Calls.Select(c => c.Name).ToArray());
        Assert.Equal("ok", Assert.Single(mcp.SendCalls).Text);
    }

    /// <summary>
    /// Três respostas sem tool disparam fallback após ToolRequiredAttempts.
    /// </summary>
    [Fact]
    public async Task HandleAsync_NoToolCallsThreeTimes_SendsFallback()
    {
        var (service, _, mcp, llm) = CreateSut(apiKey: "test-key", toolRequiredAttempts: 3);
        llm.Script =
        [
            new LlmCompletion("texto 1", []),
            new LlmCompletion("texto 2", []),
            new LlmCompletion("texto 3", [])
        ];

        await service.HandleAsync(
            new IncomingWhatsAppMessage("123@lid", "123@lid", "Oi", "msg-1"),
            CancellationToken.None);

        Assert.Equal(3, llm.Calls.Count);
        Assert.Equal(
            "Não consegui responder agora. Tenta de novo em instantes.",
            Assert.Single(mcp.SendCalls).Text);
    }

    /// <summary>
    /// Depois de duas falhas sem tool, a terceira com tool segue o fluxo.
    /// </summary>
    [Fact]
    public async Task HandleAsync_NoToolThenToolOnThirdAttempt_ExecutesTool()
    {
        var (service, _, mcp, llm) = CreateSut(apiKey: "test-key", toolRequiredAttempts: 3);
        llm.Script =
        [
            new LlmCompletion("texto 1", []),
            new LlmCompletion("texto 2", []),
            new LlmCompletion(null, [new LlmToolCall("c1", "send_message", """{"to":"123@lid","text":"foi"}""")])
        ];

        await service.HandleAsync(
            new IncomingWhatsAppMessage("123@lid", "123@lid", "Oi", "msg-1"),
            CancellationToken.None);

        Assert.Equal(3, llm.Calls.Count);
        Assert.Equal("foi", Assert.Single(mcp.SendCalls).Text);
    }

    /// <summary>
    /// Sempre tools de agenda sem send até MaxIterations gera fallback.
    /// </summary>
    [Fact]
    public async Task HandleAsync_MaxIterationsWithoutSend_SendsFallback()
    {
        var (service, _, mcp, llm) = CreateSut(apiKey: "test-key", maxIterations: 3);
        llm.Script = Enumerable.Range(0, 3)
            .Select(i => new LlmCompletion(null, [new LlmToolCall($"c{i}", "appointments_list", """{"start":"a","end":"b"}""")]))
            .ToList();
        mcp.CallHandler = (_, _) => new McpToolCallResult(true, Content: """{"ok":true,"data":[]}""");

        await service.HandleAsync(
            new IncomingWhatsAppMessage("123@lid", "123@lid", "lista", "msg-1"),
            CancellationToken.None);

        Assert.Equal(3, llm.Calls.Count);
        Assert.Equal(3, mcp.Calls.Count(c => c.Name == "appointments_list"));
        Assert.Equal(
            "Não consegui responder agora. Tenta de novo em instantes.",
            Assert.Single(mcp.SendCalls).Text);
    }

    /// <summary>
    /// Exceção do LLM cai no fallback imediatamente.
    /// </summary>
    [Fact]
    public async Task HandleAsync_LlmThrows_SendsFallback()
    {
        var (service, _, mcp, llm) = CreateSut(apiKey: "test-key");
        llm.ThrowOnCall = new LlmClientException("boom");

        await service.HandleAsync(
            new IncomingWhatsAppMessage("123@lid", "123@lid", "Oi", "msg-1"),
            CancellationToken.None);

        Assert.Single(llm.Calls);
        Assert.Equal(
            "Não consegui responder agora. Tenta de novo em instantes.",
            Assert.Single(mcp.SendCalls).Text);
    }

    /// <summary>
    /// Erro ok:false da tool volta ao modelo; o send seguinte é o que vai ao WhatsApp.
    /// </summary>
    [Fact]
    public async Task HandleAsync_ToolError_ReturnsToModelThenSend()
    {
        var (service, cache, mcp, llm) = CreateSut(apiKey: "test-key");
        llm.Script =
        [
            new LlmCompletion(null, [new LlmToolCall("c1", "appointments_create", """{"start":"x"}""")]),
            new LlmCompletion(null, [new LlmToolCall("c2", "send_message", """{"to":"123@lid","text":"Horário ocupado."}""")])
        ];
        mcp.CallHandler = (name, _) =>
            name == "appointments_create"
                ? new McpToolCallResult(false, "conflict", """{"ok":false,"status":409,"error":"conflict"}""")
                : new McpToolCallResult(true, Content: """{"ok":true}""");

        await service.HandleAsync(
            new IncomingWhatsAppMessage("123@lid", "123@lid", "marca", "msg-1"),
            CancellationToken.None);

        Assert.Equal(2, llm.Calls.Count);
        Assert.Contains(llm.Calls[1].Messages, m => m.Role == "tool" && m.Content!.Contains("conflict", StringComparison.Ordinal));
        Assert.Equal("Horário ocupado.", Assert.Single(mcp.SendCalls).Text);
        Assert.Equal("Horário ocupado.", cache.TryGet("123@lid")!.Turns[^1].Content);
    }

    /// <summary>
    /// Lista MCP vazia/falha não chama a LLM e manda fallback.
    /// </summary>
    [Fact]
    public async Task HandleAsync_ListToolsEmpty_SendsFallbackWithoutLlm()
    {
        var (service, _, mcp, llm) = CreateSut(apiKey: "test-key");
        mcp.ListToolsFails = true;

        await service.HandleAsync(
            new IncomingWhatsAppMessage("123@lid", "123@lid", "Oi", "msg-1"),
            CancellationToken.None);

        Assert.Empty(llm.Calls);
        Assert.Equal(
            "Não consegui responder agora. Tenta de novo em instantes.",
            Assert.Single(mcp.SendCalls).Text);
    }

    private static (
        ConversationService Service,
        LidCache Cache,
        FakeMcpToolClient Mcp,
        FakeLlmClient Llm) CreateSut(
        string apiKey,
        int maxIterations = 10,
        int toolRequiredAttempts = 3)
    {
        var clock = new FakeTimeProvider(DateTimeOffset.Parse("2026-12-11T12:00:00-03:00"));
        var cache = new LidCache(clock);
        var mcp = new FakeMcpToolClient();
        var llm = new FakeLlmClient();
        var service = new ConversationService(
            cache,
            mcp,
            llm,
            clock,
            Options.Create(new ConversationOptions()),
            Options.Create(new LlmOptions
            {
                ApiKey = apiKey,
                MaxIterations = maxIterations,
                ToolRequiredAttempts = toolRequiredAttempts
            }),
            NullLogger<ConversationService>.Instance);

        return (service, cache, mcp, llm);
    }
}
