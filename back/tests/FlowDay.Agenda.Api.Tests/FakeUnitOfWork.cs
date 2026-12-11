using FlowDay.Agenda.Api.Appointments;

namespace FlowDay.Agenda.Api.Tests;

public sealed class FakeUnitOfWork(FakeAppointmentRepository repository) : IUnitOfWork
{
    private FakeDatabaseTransaction? _currentTransaction;

    /// <summary>
    /// Abre uma transação em memória. Se já houver uma, devolve a mesma.
    /// </summary>
    public Task<IDatabaseTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        _currentTransaction ??= new FakeDatabaseTransaction(repository);
        return Task.FromResult<IDatabaseTransaction>(_currentTransaction);
    }

    /// <summary>
    /// Grava o rastreamento e marca a transação como confirmada.
    /// </summary>
    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        repository.Commit();
        if (_currentTransaction is null)
        {
            return;
        }

        await _currentTransaction.CommitAsync(cancellationToken);
        _currentTransaction = null;
    }

    private sealed class FakeDatabaseTransaction(FakeAppointmentRepository repository) : IDatabaseTransaction
    {
        private bool _committed;

        /// <summary>
        /// Marca a transação como confirmada.
        /// </summary>
        public Task CommitAsync(CancellationToken cancellationToken)
        {
            _ = cancellationToken;
            _committed = true;
            return Task.CompletedTask;
        }

        /// <summary>
        /// Descarta o rastreamento e encerra a transação.
        /// </summary>
        public Task RollbackAsync(CancellationToken cancellationToken)
        {
            _ = cancellationToken;
            repository.Discard();
            _committed = true;
            return Task.CompletedTask;
        }

        /// <summary>
        /// Descarta o que não foi confirmado.
        /// </summary>
        public ValueTask DisposeAsync()
        {
            if (!_committed)
            {
                repository.Discard();
            }

            return ValueTask.CompletedTask;
        }
    }
}
