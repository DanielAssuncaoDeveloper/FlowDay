using FlowDay.Agenda.Api.Appointments;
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

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppointmentDbContext>();
    await db.Database.MigrateAsync();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapAppointments();

app.Run();
