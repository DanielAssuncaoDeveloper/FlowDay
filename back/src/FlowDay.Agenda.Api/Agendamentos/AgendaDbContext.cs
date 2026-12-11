using Microsoft.EntityFrameworkCore;

namespace FlowDay.Agenda.Api.Agendamentos;

public sealed class AgendaDbContext(DbContextOptions<AgendaDbContext> options) : DbContext(options)
{
    public DbSet<Agendamento> Agendamentos => Set<Agendamento>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Agendamento>(entity =>
        {
            entity.ToTable("agendamentos", table =>
            {
                table.HasCheckConstraint("ck_agendamentos_fim_apos_inicio", "fim > inicio");
            });

            entity.HasKey(agendamento => agendamento.Id);
            entity.Property(agendamento => agendamento.Id).HasColumnName("id").HasColumnType("uuid");
            entity.Property(agendamento => agendamento.Inicio).HasColumnName("inicio").HasColumnType("timestamptz");
            entity.Property(agendamento => agendamento.Fim).HasColumnName("fim").HasColumnType("timestamptz");
        });
    }
}
