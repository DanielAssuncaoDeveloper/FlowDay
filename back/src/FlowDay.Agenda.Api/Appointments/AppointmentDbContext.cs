using Microsoft.EntityFrameworkCore;

namespace FlowDay.Agenda.Api.Appointments;

public sealed class AppointmentDbContext(DbContextOptions<AppointmentDbContext> options) : DbContext(options)
{
    public DbSet<Appointment> Appointments => Set<Appointment>();

    /// <summary>
    /// Mapeia a tabela appointments, com início e fim em timestamptz e fim posterior ao início.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.ToTable("appointments", table =>
            {
                table.HasCheckConstraint("ck_appointments_end_after_start", "ends_at > starts_at");
            });

            entity.HasKey(appointment => appointment.Id);
            entity.Property(appointment => appointment.Id).HasColumnName("id").HasColumnType("uuid");
            entity.Property(appointment => appointment.Start).HasColumnName("starts_at").HasColumnType("timestamptz");
            entity.Property(appointment => appointment.End).HasColumnName("ends_at").HasColumnType("timestamptz");
        });
    }
}
