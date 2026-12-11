using Hv.Rooms.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hv.Rooms.Infrastructure;

public sealed class CleaningStore(CleaningTaskDb tasks,InventoryDb inventory) : ICleaningStore
{
    public Task<Guid?> FindRoomAsync(Guid id,CancellationToken ct)=>tasks.Database.SqlQuery<Guid?>($"""SELECT room_id AS "Value" FROM rooms.cleaning_tasks WHERE id={id}""").SingleOrDefaultAsync(ct);
    public async Task<CleaningTaskRecord?> GetAsync(Guid id,bool forUpdate,CancellationToken ct)
    {
        if(forUpdate)return (await tasks.Database.SqlQuery<CleaningTaskRecord>($"""
            SELECT t.id AS "Id",t.room_id AS "RoomId",r.number AS "RoomNumber",t.assigned_to AS "AssigneeId",t.status AS "Status",
            t.started_at AS "StartedAt",t.completed_at AS "CompletedAt",t.created_at AS "CreatedAt",t.version AS "Version"
            FROM rooms.cleaning_tasks t JOIN rooms.rooms r ON r.id=t.room_id WHERE t.id={id} FOR UPDATE OF t
            """).ToListAsync(ct)).SingleOrDefault();
        return await tasks.Database.SqlQuery<CleaningTaskRecord>($"""
            SELECT t.id AS "Id",t.room_id AS "RoomId",r.number AS "RoomNumber",t.assigned_to AS "AssigneeId",t.status AS "Status",
            t.started_at AS "StartedAt",t.completed_at AS "CompletedAt",t.created_at AS "CreatedAt",t.version AS "Version"
            FROM rooms.cleaning_tasks t JOIN rooms.rooms r ON r.id=t.room_id WHERE t.id={id}
            """).SingleOrDefaultAsync(ct);
    }
    public async Task<IReadOnlyList<CleaningTaskRecord>> ListAsync(Guid? assignee,string? status,Guid? roomId,CancellationToken ct)=>
        await tasks.Database.SqlQuery<CleaningTaskRecord>($"""
            SELECT t.id AS "Id",t.room_id AS "RoomId",r.number AS "RoomNumber",t.assigned_to AS "AssigneeId",t.status AS "Status",
            t.started_at AS "StartedAt",t.completed_at AS "CompletedAt",t.created_at AS "CreatedAt",t.version AS "Version"
            FROM rooms.cleaning_tasks t JOIN rooms.rooms r ON r.id=t.room_id
            WHERE (CAST({assignee} AS uuid) IS NULL OR t.assigned_to={assignee}) AND (CAST({status} AS text) IS NULL OR t.status={status}) AND (CAST({roomId} AS uuid) IS NULL OR t.room_id={roomId})
            """).ToListAsync(ct);
    public async Task AssignAsync(CleaningTaskRecord task,Guid assignee,Guid actor,DateTimeOffset now,CancellationToken ct)
    {
        var n=await tasks.Database.ExecuteSqlInterpolatedAsync($"UPDATE rooms.cleaning_tasks SET assigned_to={assignee},version=version+1 WHERE id={task.Id} AND status='PENDIENTE' AND version={task.Version}",ct);
        if(n!=1)throw new InvalidOperationException("La tarea cambió bajo bloqueo.");
        await History(task,assignee,actor,"ASSIGNED",now,ct);
    }
    public async Task TransitionAsync(CleaningTaskRecord task,Guid actor,bool complete,DateTimeOffset now,CancellationToken ct)
    {
        var status=complete?"COMPLETADA":"EN_LIMPIEZA";var cleaning=complete?"LIMPIA":"EN_LIMPIEZA";
        var n=complete ? await tasks.Database.ExecuteSqlInterpolatedAsync($"UPDATE rooms.cleaning_tasks SET status={status},completed_at={now},version=version+1 WHERE id={task.Id} AND status='EN_LIMPIEZA' AND assigned_to={actor}",ct)
            : await tasks.Database.ExecuteSqlInterpolatedAsync($"UPDATE rooms.cleaning_tasks SET status={status},started_at={now},version=version+1 WHERE id={task.Id} AND status='PENDIENTE' AND assigned_to={actor}",ct);
        if(n!=1)throw new InvalidOperationException("La tarea cambió bajo bloqueo.");
        var room=complete ? await inventory.Database.ExecuteSqlInterpolatedAsync($"UPDATE rooms.rooms SET cleaning={cleaning},version=version+1 WHERE id={task.RoomId} AND cleaning='EN_LIMPIEZA' AND occupancy='LIBRE'",ct)
            : await inventory.Database.ExecuteSqlInterpolatedAsync($"UPDATE rooms.rooms SET cleaning={cleaning},version=version+1 WHERE id={task.RoomId} AND cleaning='PENDIENTE' AND occupancy='LIBRE'",ct);
        if(room!=1)throw new InvalidOperationException("La habitación cambió bajo bloqueo.");
        await History(task,actor,actor,complete?"COMPLETED":"STARTED",now,ct);
    }
    private async Task History(CleaningTaskRecord task,Guid assignee,Guid actor,string action,DateTimeOffset now,CancellationToken ct)=>
        _=await tasks.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO rooms.cleaning_task_history(id,task_id,sequence,action,actor_id,assignee_id,at) VALUES({Guid.NewGuid()},{task.Id},{task.Version+1},{action},{actor},{assignee},{now})",ct);
}
