namespace FlowDay.Mcp.Agenda;

public sealed class AgendaApiOptions
{
    public const string SectionName = "AgendaApi";

    public string BaseUrl { get; set; } = string.Empty;

    public int TimeoutSeconds { get; set; } = 30;
}
