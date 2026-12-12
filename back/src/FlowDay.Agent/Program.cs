using FlowDay.Agent.Cache;
using FlowDay.Agent.Conversation;
using FlowDay.Agent.Llm;
using FlowDay.Agent.Mcp;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<LidCache>();
builder.Services.AddSingleton<MessageIdDedup>();
builder.Services.Configure<ConversationOptions>(builder.Configuration.GetSection(ConversationOptions.SectionName));
builder.Services.Configure<McpOptions>(builder.Configuration.GetSection(McpOptions.SectionName));
builder.Services.Configure<LlmOptions>(builder.Configuration.GetSection(LlmOptions.SectionName));
builder.Services.AddScoped<IMcpToolClient, McpToolClient>();
builder.Services.AddHttpClient<ILlmClient, OpenAiChatLlmClient>((sp, client) =>
{
    var opts = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<LlmOptions>>().Value;
    var seconds = opts.TimeoutSeconds > 0 ? opts.TimeoutSeconds : 30;
    client.Timeout = TimeSpan.FromSeconds(seconds);
});
builder.Services.AddScoped<ConversationService>();

var app = builder.Build();

app.MapControllers();

app.Run();
