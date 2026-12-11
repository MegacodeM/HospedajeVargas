using Hv.Rooms.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hv.Rooms.Infrastructure;

public sealed class WorkerCleaningTasks(CleaningTaskDb db) : IWorkerCleaningTasks
{
    public Task<bool> HasOpenTasksAsync(Guid workerId,CancellationToken ct)
    {
        if(db.Database.CurrentTransaction is null)throw new InvalidOperationException("Se requiere una transacción compartida.");
        return db.Database.SqlQuery<bool>($"""SELECT EXISTS(SELECT FROM rooms.cleaning_tasks WHERE assigned_to={workerId} AND status IN ('PENDIENTE','EN_LIMPIEZA')) AS "Value" """).SingleAsync(ct);
    }
}
