namespace FlowDay.Agenda.Api.Appointments;

public interface IUnitOfWork
{
    /// <summary>
    /// Abre uma transação. Se já houver uma, devolve a mesma.
    /// </summary>
    Task<IDatabaseTransaction> BeginTransactionAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Grava o que está no rastreamento e confirma a transação.
    /// </summary>
    Task CommitAsync(CancellationToken cancellationToken);
}
