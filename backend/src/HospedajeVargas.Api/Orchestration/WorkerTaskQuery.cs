using Hv.Identity.Contracts;
using Hv.Rooms.Contracts;

namespace HospedajeVargas.Api.Orchestration;

public sealed class WorkerTaskQuery(IWorkerCleaningTasks tasks) : IWorkerTaskQuery
{
    public async Task<bool?> HasOpenTasksAsync(Guid workerId,CancellationToken cancellationToken=default) =>
        await tasks.HasOpenTasksAsync(workerId,cancellationToken);
}
