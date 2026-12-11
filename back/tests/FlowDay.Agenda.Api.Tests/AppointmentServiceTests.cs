using FlowDay.Agenda.Api.Appointments;
using Xunit;

namespace FlowDay.Agenda.Api.Tests;

public sealed class AppointmentServiceTests
{
    private static readonly TimeSpan Offset = TimeSpan.FromHours(-3);

    private readonly FakeAppointmentRepository _repository = new();
    private readonly AppointmentService _service;

    /// <summary>
    /// Prepara o serviço com o repositório e a unidade de trabalho em memória.
    /// </summary>
    public AppointmentServiceTests()
    {
        _service = new AppointmentService(_repository, new FakeUnitOfWork(_repository));
    }

    /// <summary>
    /// Sem fim informado, o agendamento dura uma hora e fica gravado.
    /// </summary>
    [Fact]
    public async Task WithoutEnd_UsesOneHourDuration()
    {
        var start = At(10, 0);

        var result = await _service.CreateAsync(start, null, CancellationToken.None);

        Assert.Equal(CreateAppointmentStatus.Created, result.Status);
        Assert.NotNull(result.Appointment);
        Assert.NotEqual(Guid.Empty, result.Appointment.Id);
        Assert.Equal(start, result.Appointment.Start);
        Assert.Equal(start.AddHours(1), result.Appointment.End);
        Assert.Equal(result.Appointment, Assert.Single(_repository.Appointments));
    }

    /// <summary>
    /// Fim igual ou anterior ao início é recusado e nada é gravado.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    public async Task EndBeforeOrEqualToStart_IsRejected(int durationMinutes)
    {
        var start = At(10, 0);

        var result = await _service.CreateAsync(start, start.AddMinutes(durationMinutes), CancellationToken.None);

        Assert.Equal(CreateAppointmentStatus.InvalidEnd, result.Status);
        Assert.Null(result.Appointment);
        Assert.Empty(_repository.Appointments);
    }

    /// <summary>
    /// Horários que só se encostam, como 09h–10h e 11h–12h diante de 10h–11h, não conflitam.
    /// </summary>
    [Fact]
    public async Task TouchingEdges_DoNotConflict()
    {
        var start = At(10, 0);
        var existing = await _service.CreateAsync(start, start.AddHours(1), CancellationToken.None);

        var before = await _service.CreateAsync(start.AddHours(-1), start, CancellationToken.None);
        var after = await _service.CreateAsync(start.AddHours(1), start.AddHours(2), CancellationToken.None);

        Assert.Equal(CreateAppointmentStatus.Created, existing.Status);
        Assert.Equal(CreateAppointmentStatus.Created, before.Status);
        Assert.Equal(CreateAppointmentStatus.Created, after.Status);
        Assert.Equal(3, _repository.Appointments.Count);
    }

    /// <summary>
    /// Sobreposição no começo ou no fim do horário existente é conflito e não grava.
    /// </summary>
    [Fact]
    public async Task Overlap_Conflicts()
    {
        var start = At(10, 0);
        await _service.CreateAsync(start, start.AddHours(1), CancellationToken.None);

        var overlapsStart = await _service.CreateAsync(
            start.AddMinutes(-30),
            start.AddMinutes(30),
            CancellationToken.None);
        var overlapsEnd = await _service.CreateAsync(
            start.AddMinutes(30),
            start.AddHours(1),
            CancellationToken.None);

        Assert.Equal(CreateAppointmentStatus.Conflict, overlapsStart.Status);
        Assert.Null(overlapsStart.Appointment);
        Assert.Equal(CreateAppointmentStatus.Conflict, overlapsEnd.Status);
        Assert.Null(overlapsEnd.Appointment);
        Assert.Single(_repository.Appointments);
    }

    /// <summary>
    /// A consulta devolve só quem cruza o período, do início mais cedo para o mais tarde.
    /// </summary>
    [Fact]
    public async Task Query_ReturnsOnlyCrossings_OrderedByStart()
    {
        var queryStart = At(10, 0);
        var queryEnd = At(12, 0);
        Store(At(11, 30), At(12, 30));
        Store(At(9, 30), At(10, 30));
        Store(At(12, 0), At(13, 0));
        Store(At(10, 30), At(11, 30));
        Store(At(9, 0), At(10, 0));
        Store(At(8, 0), At(9, 0));
        Store(At(7, 0), At(15, 0));

        var result = await _service.ListAsync(queryStart, queryEnd, CancellationToken.None);

        Assert.Equal(
            [
                At(7, 0),
                At(9, 30),
                At(10, 30),
                At(11, 30)
            ],
            result.Select(appointment => appointment.Start).ToArray());
        Assert.Equal(
            [
                At(15, 0),
                At(10, 30),
                At(11, 30),
                At(12, 30)
            ],
            result.Select(appointment => appointment.End).ToArray());
    }

    /// <summary>
    /// Guarda um agendamento direto no repositório falso.
    /// </summary>
    private void Store(DateTimeOffset start, DateTimeOffset end)
    {
        _repository.Store(new Appointment
        {
            Id = Guid.CreateVersion7(),
            Start = start,
            End = end
        });
    }

    /// <summary>
    /// Monta um horário do dia 10 de dezembro de 2026 no fuso -03:00.
    /// </summary>
    private static DateTimeOffset At(int hour, int minute)
        => new(2026, 12, 10, hour, minute, 0, Offset);
}
