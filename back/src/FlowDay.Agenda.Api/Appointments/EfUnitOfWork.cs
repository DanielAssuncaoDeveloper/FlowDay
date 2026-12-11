using System.Data;
using Microsoft.EntityFrameworkCore;

namespace FlowDay.Agenda.Api.Appointments;

public sealed class EfUnitOfWork(AppointmentDbContext db) : IUnitOfWork
{
    /// <summary>
    /// Abre uma transação serializável, executa a ação e confirma.
    /// </summary>
    public async Task ExecuteAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        await action(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
