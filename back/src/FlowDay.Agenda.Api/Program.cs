using FlowDay.Agenda.Api.Appointments;
using FlowDay.Agenda.Api.Messages;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Agenda");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("The Agenda connection string is not configured.");
}

builder.Services.AddDbContext<AppointmentDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IAppointmentRepository, AppointmentRepository>();
builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
builder.Services.AddScoped<AppointmentService>();

builder.Services.Configure<WahaOptions>(builder.Configuration.GetSection(WahaOptions.SectionName));
builder.Services.AddHttpClient<IWahaClient, WahaClient>((sp, client) =>
{
    var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<WahaOptions>>().Value;
    if (string.IsNullOrWhiteSpace(options.BaseUrl))
    {
        throw new InvalidOperationException("Waha:BaseUrl is not configured.");
    }

    client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddScoped<MessageService>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppointmentDbContext>();
    await db.Database.MigrateAsync();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapAppointments();
app.MapMessages();

app.Run();
