using System.Data;
using Microsoft.EntityFrameworkCore;

namespace FlowDay.Agenda.Api.Appointments;

public sealed class EfUnitOfWork(AppointmentDbContext db) : IUnitOfWork
{
    private DatabaseTransaction? _currentTransaction;

    /// <summary>
    /// Abre uma transação serializável. Se já houver uma, devolve a mesma.
    /// </summary>
    public async Task<IDatabaseTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        if (_currentTransaction is not null)
        {
            return _currentTransaction;
        }

        var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        _currentTransaction = new DatabaseTransaction(transaction);
        return _currentTransaction;
    }

    /// <summary>
    /// Grava as alterações rastreadas e confirma a transação aberta.
    /// </summary>
    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        await db.SaveChangesAsync(cancellationToken);
        if (_currentTransaction is null)
        {
            return;
        }

        await _currentTransaction.CommitAsync(cancellationToken);
        _currentTransaction = null;
    }
}
