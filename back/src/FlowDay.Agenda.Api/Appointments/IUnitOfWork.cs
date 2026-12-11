namespace FlowDay.Agenda.Api.Appointments;

public interface IUnitOfWork
{
    /// <summary>
    /// Executa as operações na mesma transação e confirma se nenhuma falhar.
    /// </summary>
    Task ExecuteAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken);
}
