using Hv.Rooms.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hv.Rooms.Infrastructure;

public sealed class OperationalStore(InventoryDb db,CleaningTaskDb tasks) : IOperationalStore
{
    public async Task LockAsync(Guid roomId,CancellationToken ct) =>
        _=await db.Database.SqlQuery<Guid>($"""SELECT id AS "Value" FROM rooms.operational_blocks WHERE room_id={roomId} AND closed_at IS NULL ORDER BY id FOR UPDATE""").ToListAsync(ct);
    public Task<bool> AllowsAsync(Guid roomId,DateOnly arrival,DateOnly departure,DateTimeOffset now,CancellationToken ct)=>
        db.Database.SqlQuery<bool>($"""
          SELECT NOT EXISTS(SELECT FROM rooms.operational_blocks WHERE room_id={roomId} AND created_at<={now}
          AND (closed_at IS NULL OR closed_at>{now}) AND (kind='CRITICO' OR daterange(start_date,end_date,'[)') && daterange({arrival},{departure},'[)'))) AS "Value"
          """).SingleAsync(ct);
    public Task<bool> AllowsExistingReservationAsync(Guid reservationId,Guid roomId,DateOnly arrival,DateOnly departure,DateTimeOffset now,CancellationToken ct)=>
        tasks.Database.SqlQuery<bool>($"""
          SELECT NOT EXISTS(SELECT FROM rooms.operational_blocks b WHERE b.room_id={roomId} AND b.created_at<={now}
            AND (b.closed_at IS NULL OR b.closed_at>{now}) AND (b.kind='CRITICO' OR daterange(b.start_date,b.end_date,'[)') && daterange({arrival},{departure},'[)'))
            AND (b.kind='PLANIFICADO' OR NOT EXISTS(SELECT FROM rooms.incidents i JOIN rooms.incident_reservation_impacts a ON a.incident_id=i.id
              WHERE i.block_id=b.id AND i.status='ABIERTA' AND a.reservation_id={reservationId}))) AS "Value"
          """).SingleAsync(ct);
    public Task<bool> HasOpenBlocksAsync(Guid roomId,CancellationToken ct)=>
        db.Database.SqlQuery<bool>($"""SELECT EXISTS(SELECT FROM rooms.operational_blocks WHERE room_id={roomId} AND closed_at IS NULL AND (kind='CRITICO' OR end_date>(clock_timestamp() AT TIME ZONE 'America/Lima')::date)) AS "Value" """).SingleAsync(ct);
    public Task<string> StateAsync(Guid roomId,DateTimeOffset now,CancellationToken ct)=>db.Database.SqlQuery<string>($"""
        SELECT CASE WHEN EXISTS(SELECT FROM rooms.operational_blocks WHERE room_id={roomId} AND kind='CRITICO' AND created_at<={now} AND (closed_at IS NULL OR closed_at>{now})) THEN 'FUERA_DE_SERVICIO'
        WHEN EXISTS(SELECT FROM rooms.operational_blocks WHERE room_id={roomId} AND kind='PLANIFICADO' AND created_at<={now} AND (closed_at IS NULL OR closed_at>{now}) AND ({now} AT TIME ZONE 'America/Lima')::date>=start_date AND ({now} AT TIME ZONE 'America/Lima')::date<end_date) THEN 'MANTENIMIENTO' ELSE 'OPERATIVA' END AS "Value"
        """).SingleAsync(ct);
    public async Task RecordRoomStateAsync(Guid roomId,DateTimeOffset now,CancellationToken ct)
    {
        var state=await StateAsync(roomId,now,ct);
        var changed=await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE rooms.rooms SET version=version+1 WHERE id={roomId}",ct);
        if(changed!=1)throw new InvalidOperationException("Habitación no encontrada bajo bloqueo.");
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO rooms.inventory_history(id,room_id,effective_at,sequence,active,type_id,capacity,operability_snapshot) SELECT {Guid.NewGuid()},id,{now},version,active,type_id,capacity,{state} FROM rooms.rooms WHERE id={roomId}",ct);
    }
    public Task<Guid?> FindIncidentRoomAsync(Guid id,CancellationToken ct)=>db.Database.SqlQuery<Guid?>($"""SELECT room_id AS "Value" FROM rooms.incidents WHERE id={id}""").SingleOrDefaultAsync(ct);
    public Task<Guid?> FindBlockRoomAsync(Guid id,CancellationToken ct)=>db.Database.SqlQuery<Guid?>($"""SELECT room_id AS "Value" FROM rooms.operational_blocks WHERE id={id}""").SingleOrDefaultAsync(ct);
    public async Task<IncidentRecord?> GetIncidentAsync(Guid id,bool forUpdate,CancellationToken ct)
    {
        if(forUpdate)return (await db.Database.SqlQuery<IncidentRecord>($"""SELECT id AS "Id",room_id AS "RoomId",task_id AS "TaskId",severity AS "Severity",description AS "Description",status AS "Status",created_at AS "CreatedAt",block_id AS "BlockId",version AS "Version" FROM rooms.incidents WHERE id={id} FOR UPDATE""").ToListAsync(ct)).SingleOrDefault();
        return await db.Database.SqlQuery<IncidentRecord>($"""SELECT id AS "Id",room_id AS "RoomId",task_id AS "TaskId",severity AS "Severity",description AS "Description",status AS "Status",created_at AS "CreatedAt",block_id AS "BlockId",version AS "Version" FROM rooms.incidents WHERE id={id}""").SingleOrDefaultAsync(ct);
    }
    public async Task<BlockView?> GetBlockAsync(Guid id,bool forUpdate,CancellationToken ct)
    {
        if(forUpdate)return (await db.Database.SqlQuery<BlockView>($"""SELECT id AS "Id",room_id AS "RoomId",kind AS "Kind",start_date AS "StartDate",end_date AS "EndDate",closed_at AS "ClosedAt",version AS "Version" FROM rooms.operational_blocks WHERE id={id} FOR UPDATE""").ToListAsync(ct)).SingleOrDefault();
        return await db.Database.SqlQuery<BlockView>($"""SELECT id AS "Id",room_id AS "RoomId",kind AS "Kind",start_date AS "StartDate",end_date AS "EndDate",closed_at AS "ClosedAt",version AS "Version" FROM rooms.operational_blocks WHERE id={id}""").SingleOrDefaultAsync(ct);
    }
    public async Task CreateIncidentAsync(Guid id,Guid? blockId,Guid roomId,Guid? taskId,string severity,string description,Guid actor,DateTimeOffset now,CancellationToken ct)
    {
        if(blockId is Guid block)
        {
            var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now,TimeZoneInfo.FindSystemTimeZoneById("America/Lima")).DateTime);
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO rooms.operational_blocks(id,room_id,kind,start_date,created_at,created_by,reason,version) VALUES({block},{roomId},'CRITICO',{today},{now},{actor},{description},1)",ct);
        }
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO rooms.incidents(id,room_id,task_id,severity,description,status,created_at,created_by,block_id,version) VALUES({id},{roomId},{taskId},{severity},{description},'ABIERTA',{now},{actor},{blockId},1)",ct);
        await History(roomId,id,"INCIDENT_CREATED",actor,now,null,ct);
    }
    public async Task CreatePlanAsync(Guid id,Guid roomId,DateOnly start,DateOnly end,string reason,Guid actor,DateTimeOffset now,CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO rooms.operational_blocks(id,room_id,kind,start_date,end_date,created_at,created_by,reason,version) VALUES({id},{roomId},'PLANIFICADO',{start},{end},{now},{actor},{reason},1)",ct);
        await History(roomId,id,"PLAN_CREATED",actor,now,reason,ct);
    }
    public async Task ResolveIncidentAsync(IncidentRecord incident,string reason,Guid actor,DateTimeOffset now,CancellationToken ct)
    {
        var n=await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE rooms.incidents SET status='RESUELTA',resolved_at={now},resolved_by={actor},resolve_reason={reason},version=version+1 WHERE id={incident.Id} AND status='ABIERTA' AND version={incident.Version}",ct);
        if(n!=1)throw new InvalidOperationException("La incidencia cambió bajo bloqueo.");
        if(incident.BlockId is Guid id)
        {
            var block=await GetBlockAsync(id,true,ct)??throw new InvalidOperationException("Falta bloqueo de incidencia.");
            await CloseBlockAsync(block,reason,actor,now,ct);
        }
        await History(incident.RoomId,incident.Id,"INCIDENT_RESOLVED",actor,now,reason,ct);
    }
    public async Task CloseBlockAsync(BlockView block,string reason,Guid actor,DateTimeOffset now,CancellationToken ct)
    {
        var n=await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE rooms.operational_blocks SET closed_at={now},closed_by={actor},close_reason={reason},version=version+1 WHERE id={block.Id} AND closed_at IS NULL AND version={block.Version}",ct);
        if(n!=1)throw new InvalidOperationException("El bloqueo cambió bajo bloqueo.");
        await History(block.RoomId,block.Id,"BLOCK_CLOSED",actor,now,reason,ct);
    }
    public async Task RecordImpactsAsync(Guid incidentId,Guid roomId,IReadOnlyCollection<Guid> reservations,CancellationToken ct)
    {
        foreach(var id in reservations)await tasks.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO rooms.incident_reservation_impacts(incident_id,reservation_id,room_id) VALUES({incidentId},{id},{roomId})",ct);
    }
    private async Task History(Guid roomId,Guid resource,string action,Guid actor,DateTimeOffset now,string? reason,CancellationToken ct)=>
        _=await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO rooms.operational_history(id,room_id,resource_id,action,actor_id,at,reason) VALUES({Guid.NewGuid()},{roomId},{resource},{action},{actor},{now},{reason})",ct);
    public async Task<OperationalPage<IncidentView>> ListIncidentsAsync(int page,int size,string? status,Guid? roomId,CancellationToken ct)
    {
        var query=db.Database.SqlQuery<IncidentView>($"""SELECT id AS "Id",room_id AS "RoomId",severity AS "Severity",description AS "Description",status AS "Status",created_at AS "CreatedAt",block_id AS "BlockId",version AS "Version" FROM rooms.incidents""")
            .Where(x=>(status==null || x.Status==status) && (roomId==null || x.RoomId==roomId));
        var total=await query.CountAsync(ct);var skip=((long)page-1)*size;
        return new(skip>=total?[]:await query.OrderByDescending(x=>x.CreatedAt).ThenBy(x=>x.Id).Skip((int)skip).Take(size).ToListAsync(ct),page,size,total);
    }
    public async Task<OperationalPage<BlockView>> ListBlocksAsync(Guid roomId,int page,int size,CancellationToken ct)
    {
        var query=db.Database.SqlQuery<BlockView>($"""SELECT id AS "Id",room_id AS "RoomId",kind AS "Kind",start_date AS "StartDate",end_date AS "EndDate",closed_at AS "ClosedAt",version AS "Version" FROM rooms.operational_blocks""").Where(x=>x.RoomId==roomId);
        var total=await query.CountAsync(ct);var skip=((long)page-1)*size;
        return new(skip>=total?[]:await query.OrderByDescending(x=>x.StartDate).ThenBy(x=>x.Id).Skip((int)skip).Take(size).ToListAsync(ct),page,size,total);
    }
}
