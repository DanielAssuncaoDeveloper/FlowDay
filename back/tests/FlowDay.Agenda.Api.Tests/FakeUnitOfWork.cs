using FlowDay.Agenda.Api.Appointments;

namespace FlowDay.Agenda.Api.Tests;

public sealed class FakeUnitOfWork : IUnitOfWork
{
    /// <summary>
    /// Executa a ação na hora. Em memória não há transação de banco.
    /// </summary>
    public Task ExecuteAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken)
        => action(cancellationToken);
}
