using Microsoft.EntityFrameworkCore.Storage;

namespace FlowDay.Agenda.Api.Appointments;

public sealed class DatabaseTransaction(IDbContextTransaction transaction) : IDatabaseTransaction
{
    private bool _committed;

    /// <summary>
    /// Confirma a transação uma única vez.
    /// </summary>
    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        if (_committed)
        {
            return;
        }

        await transaction.CommitAsync(cancellationToken);
        _committed = true;
    }

    /// <summary>
    /// Desfaz a transação.
    /// </summary>
    public async Task RollbackAsync(CancellationToken cancellationToken)
    {
        await transaction.RollbackAsync(cancellationToken);
        _committed = true;
    }

    /// <summary>
    /// Desfaz o que não foi confirmado e libera a transação.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        try
        {
            if (!_committed)
            {
                await RollbackAsync(CancellationToken.None);
            }
        }
        finally
        {
            await transaction.DisposeAsync();
        }
    }
}
