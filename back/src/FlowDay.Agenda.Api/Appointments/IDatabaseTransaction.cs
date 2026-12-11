namespace FlowDay.Agenda.Api.Appointments;

public interface IDatabaseTransaction : IAsyncDisposable
{
    /// <summary>
    /// Confirma a transação do banco.
    /// </summary>
    Task CommitAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Desfaz a transação do banco.
    /// </summary>
    Task RollbackAsync(CancellationToken cancellationToken);
}
