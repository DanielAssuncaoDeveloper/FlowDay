using FlowDay.Agent.Cache;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSingleton<LidCache>();

var app = builder.Build();

app.MapControllers();

app.Run();
