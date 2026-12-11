namespace FlowDay.Agenda.Api.Messages;

public sealed class WahaOptions
{
    public const string SectionName = "Waha";

    public string BaseUrl { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;

    public string Session { get; set; } = "default";
}
