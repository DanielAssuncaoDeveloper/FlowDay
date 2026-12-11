using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FlowDay.Agenda.Api.Agendamentos;

public sealed class AgendaDbContextFactory : IDesignTimeDbContextFactory<AgendaDbContext>
{
    public AgendaDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AgendaDbContext>()
            .UseNpgsql("Host=localhost;Database=agenda;Username=flowday")
            .Options;

        return new AgendaDbContext(options);
    }
}
