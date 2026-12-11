namespace FlowDay.Agent.Cache;

public sealed record ConversationTurn(string Role, string Content, DateTimeOffset At);
