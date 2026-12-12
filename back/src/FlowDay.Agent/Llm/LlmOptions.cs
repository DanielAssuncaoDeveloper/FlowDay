namespace FlowDay.Agent.Llm;

public sealed class LlmOptions
{
    public const string SectionName = "Llm";

    public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta/openai/";

    public string ApiKey { get; set; } = string.Empty;

    public string Model { get; set; } = "gemini-3.8-flash";

    public int MaxIterations { get; set; } = 10;

    public int ToolRequiredAttempts { get; set; } = 3;

    public int ToolContentMaxChars { get; set; } = 8000;

    public int TimeoutSeconds { get; set; } = 30;
}
