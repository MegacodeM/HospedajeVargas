using Hv.Identity.Contracts;

namespace Hv.Identity.Infrastructure;

// Hasta T14 no se puede afirmar que un trabajador carece de tareas abiertas.
public sealed class UnavailableWorkerTaskQuery : IWorkerTaskQuery
{
    public Task<bool?> HasOpenTasksAsync(Guid workerId, CancellationToken cancellationToken = default) => Task.FromResult<bool?>(null);
}
