using FlowDay.Agent.Cache;
using FlowDay.Agent.Conversation;
using FlowDay.Agent.Mcp;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<LidCache>();
builder.Services.Configure<ConversationOptions>(builder.Configuration.GetSection(ConversationOptions.SectionName));
builder.Services.Configure<McpOptions>(builder.Configuration.GetSection(McpOptions.SectionName));
builder.Services.AddSingleton<IMcpToolClient, McpToolClient>();
builder.Services.AddScoped<ConversationService>();

var app = builder.Build();

app.MapControllers();

app.Run();
