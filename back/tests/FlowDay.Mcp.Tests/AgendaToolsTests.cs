using FlowDay.Mcp.Agenda;
using FlowDay.Mcp.Tools;
using Xunit;

namespace FlowDay.Mcp.Tests;

public sealed class AgendaToolsTests
{
    /// <summary>
    /// As três tools encaminham para o client da API.
    /// </summary>
    [Fact]
    public async Task Tools_DelegateToAgendaApiClient()
    {
        var fake = new FakeAgendaApiClient();
        var tools = new AgendaTools(fake);

        fake.ListResult = ToolCallResult.Success(200, Array.Empty<object>());
        fake.CreateResult = ToolCallResult.Failure(409, "conflict");
        fake.SendResult = ToolCallResult.Success(202, new { id = "msg-1" });

        var list = await tools.AppointmentsList("a", "b", CancellationToken.None);
        var create = await tools.AppointmentsCreate("a", null, CancellationToken.None);
        var send = await tools.SendMessage("to", "text", CancellationToken.None);

        Assert.True(list.Ok);
        Assert.False(create.Ok);
        Assert.Equal(409, create.Status);
        Assert.True(send.Ok);
        Assert.Equal(("a", "b"), fake.ListCall);
        Assert.Equal(("a", (string?)null), fake.CreateCall);
        Assert.Equal(("to", "text"), fake.SendCall);
    }

    private sealed class FakeAgendaApiClient : IAgendaApiClient
    {
        public ToolCallResult ListResult { get; set; } = ToolCallResult.Success(200, null);
        public ToolCallResult CreateResult { get; set; } = ToolCallResult.Success(201, null);
        public ToolCallResult SendResult { get; set; } = ToolCallResult.Success(202, null);

        public (string Start, string End)? ListCall { get; private set; }
        public (string Start, string? End)? CreateCall { get; private set; }
        public (string To, string Text)? SendCall { get; private set; }

        public Task<ToolCallResult> ListAppointmentsAsync(string start, string end, CancellationToken cancellationToken)
        {
            ListCall = (start, end);
            return Task.FromResult(ListResult);
        }

        public Task<ToolCallResult> CreateAppointmentAsync(string start, string? end, CancellationToken cancellationToken)
        {
            CreateCall = (start, end);
            return Task.FromResult(CreateResult);
        }

        public Task<ToolCallResult> SendMessageAsync(string to, string text, CancellationToken cancellationToken)
        {
            SendCall = (to, text);
            return Task.FromResult(SendResult);
        }
    }
}
