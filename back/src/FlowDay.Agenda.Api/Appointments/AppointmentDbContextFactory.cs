using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FlowDay.Agenda.Api.Appointments;

public sealed class AppointmentDbContextFactory : IDesignTimeDbContextFactory<AppointmentDbContext>
{
    /// <summary>
    /// Monta o contexto apenas para gerar migrations, sem abrir conexão.
    /// </summary>
    public AppointmentDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppointmentDbContext>()
            .UseNpgsql("Host=localhost;Database=agenda;Username=flowday")
            .Options;

        return new AppointmentDbContext(options);
    }
}
