using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Hv.BuildingBlocks.Events;
using Hv.BuildingBlocks.Transactions;
using Hv.Identity.Contracts;
using Hv.Reporting.Contracts;
using Hv.Reservations.Application;
using Hv.Reservations.Contracts;
using Hv.Rooms.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace HospedajeVargas.Api.Orchestration;

public sealed class OperationalCoordinator(NpgsqlConnection connection,DbContext[] contexts,IIdentityFacade identity,IRoomsFacade rooms,
    IOperationalStore store,ICleaningStore cleaning,IOperationalReservationCommitments reservations,IExpiryStore expiry,IAuditWriter audit,OutboxStore outbox) : IOperationalService
{
    private NpgsqlTransaction Tx=>(NpgsqlTransaction)contexts[0].Database.CurrentTransaction!.GetDbTransaction();
    public Task<OperationalResult> CreateIncidentAsync(OperationalActor actor,Guid roomId,Guid key,CreateIncident input,CancellationToken ct)
    {
        var description=input.Description?.Trim();
        if(roomId==Guid.Empty || key==Guid.Empty || input.Severity is not ("NORMAL" or "CRITICA") || string.IsNullOrWhiteSpace(description) || description.Length>500 || description.Contains('\0') || input.TaskId==Guid.Empty)return Task.FromResult(new OperationalResult(400));
        if(actor.Role=="HOUSEKEEPING" && input.TaskId is null)return Task.FromResult(new OperationalResult(400));
        return Run(actor,roomId,key,"incident.create",new {roomId,input.TaskId,input.Severity,description},async(now,t)=>
        {
            var id=Guid.NewGuid();Guid? block=input.Severity=="CRITICA"?Guid.NewGuid():null;
            await store.CreateIncidentAsync(id,block,roomId,input.TaskId,input.Severity!,description!,actor.Id,now,t);
            if(block is not null)
            {
                await store.RecordImpactsAsync(id,roomId,await reservations.AffectedAsync(roomId,now,t),t);
                await store.RecordRoomStateAsync(roomId,now,t);
                var recipients=await identity.GetOperationalStaffIdsAsync(t);
                await outbox.AppendAsync(OutboxProducer.Rooms,connection,Tx,new(Guid.NewGuid(),OutboxEventType.CriticalIncidentOpened,now,id,actor.CorrelationId,new(RoomId:roomId),recipients),t);
            }
            return new(201,new(id,roomId,input.Severity!,description!,"ABIERTA",now,block,1));
        },ct,input.TaskId);
    }
    public Task<OperationalResult> PlanAsync(OperationalActor actor,Guid roomId,Guid key,PlanMaintenance input,CancellationToken ct)
    {
        var reason=input.Reason?.Trim();
        if(roomId==Guid.Empty || key==Guid.Empty || input.StartDate>=input.EndDate || string.IsNullOrWhiteSpace(reason) || reason.Length>500 || reason.Contains('\0'))return Task.FromResult(new OperationalResult(400));
        return Run(actor,roomId,key,"maintenance.plan",new {roomId,input.StartDate,input.EndDate,reason},async(now,t)=>
        {
            var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now,TimeZoneInfo.FindSystemTimeZoneById("America/Lima")).DateTime);
            if(input.StartDate<today)return new(400);
            if((await reservations.OverlappingAsync(roomId,input.StartDate,input.EndDate,now,t)).Count>0)return new(409);
            var id=Guid.NewGuid();await store.CreatePlanAsync(id,roomId,input.StartDate,input.EndDate,reason!,actor.Id,now,t);
            await store.RecordRoomStateAsync(roomId,now,t);
            return new(201,Block:new(id,roomId,"PLANIFICADO",input.StartDate,input.EndDate,null,1));
        },ct);
    }
    public async Task<OperationalResult> ResolveAsync(OperationalActor actor,Guid id,Guid key,bool incident,ResolveOperational input,CancellationToken ct)
    {
        var reason=input.Reason?.Trim();
        if(id==Guid.Empty || key==Guid.Empty || !input.Verified || string.IsNullOrWhiteSpace(reason) || reason.Length>500 || reason.Contains('\0'))return new(400);
        var room=incident?await store.FindIncidentRoomAsync(id,ct):await store.FindBlockRoomAsync(id,ct);if(room is null)return new(404);
        return await Run(actor,room.Value,key,incident?"incident.resolve":"maintenance.close",new {id,input.Verified,reason},async(now,t)=>
        {
            if(incident)
            {
                var row=await store.GetIncidentAsync(id,true,t);if(row is null || row.RoomId!=room)return new(404);
                if(row.Status!="ABIERTA")return new(409);
                await store.ResolveIncidentAsync(row,reason!,actor.Id,now,t);
                if(row.BlockId is not null)await store.RecordRoomStateAsync(room.Value,now,t);
                return new(200,new(row.Id,row.RoomId,row.Severity,row.Description,"RESUELTA",row.CreatedAt,row.BlockId,row.Version+1));
            }
            var block=await store.GetBlockAsync(id,true,t);if(block is null || block.RoomId!=room)return new(404);
            if(block.Kind!="PLANIFICADO" || block.ClosedAt is not null)return new(409);
            await store.CloseBlockAsync(block,reason!,actor.Id,now,t);await store.RecordRoomStateAsync(room.Value,now,t);
            return new(200,Block:block with {ClosedAt=now,Version=block.Version+1});
        },ct,incidentId:incident?id:null);
    }
    private async Task<OperationalResult> Run(OperationalActor actor,Guid room,Guid key,string operation,object body,
        Func<DateTimeOffset,CancellationToken,Task<OperationalResult>> work,CancellationToken ct,Guid? taskId=null,Guid? incidentId=null)
    {
        var fingerprint=SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new {v=1,body})));
        for(var attempt=0;attempt<3;attempt++)
        {
            try
            {
                if(connection.State!=System.Data.ConnectionState.Open)await connection.OpenAsync(ct);
                var result=new OperationalResult(503);
                await SharedUnitOfWork.ExecuteAsync(connection,contexts,async t=>
                {
                    await using(var limits=new NpgsqlCommand("SET LOCAL lock_timeout='2s'; SET LOCAL statement_timeout='5s'",connection,Tx))await limits.ExecuteNonQueryAsync(t);
                    await identity.LockAccountsAsync([actor.Id],t);var session=await identity.ValidateSessionAsync(actor.Id,actor.SessionId,t);
                    if(session is null){result=new(401);return;}
                    var permitted=operation=="incident.create"?actor.Role is "ADMIN" or "RECEPTIONIST" or "HOUSEKEEPING":actor.Role=="ADMIN";
                    if(!permitted || session.Role!=actor.Role){result=new(403);return;}
                    await rooms.LockInventoryAsync([room],t);
                    CleaningTaskRecord? incidentTask=null;
                    if(taskId is Guid taskKey)
                    {
                        incidentTask=await cleaning.GetAsync(taskKey,true,t);
                        if(incidentTask is null || incidentTask.RoomId!=room || (actor.Role=="HOUSEKEEPING" && incidentTask.AssigneeId!=actor.Id)){result=new(404);return;}
                    }
                    if(incidentId is Guid incidentKey)
                    {
                        var locked=await store.GetIncidentAsync(incidentKey,true,t);if(locked is null || locked.RoomId!=room){result=new(404);return;}
                    }
                    var pending=operation=="maintenance.plan"?await expiry.LockPendingAsync(room,t):[];
                    await store.LockAsync(room,t);
                    var replay=await Replay(actor.Id,operation,key,t);
                    if(replay is not null){result=CryptographicOperations.FixedTimeEquals(replay.Value.Fingerprint,fingerprint)?replay.Value.Result with {Replay=true}:new(409,Code:"IDEMPOTENCY_KEY_REUSED");return;}
                    if(actor.Role=="HOUSEKEEPING" && incidentTask?.Status is not ("PENDIENTE" or "EN_LIMPIEZA")){result=new(404);return;}
                    session=await identity.ValidateSessionAsync(actor.Id,actor.SessionId,t);
                    if(session is null){result=new(401);return;}if(session.Role!=actor.Role){result=new(403);return;}
                    await Claim(actor.Id,operation,key,fingerprint,room,t);
                    var now=await Now(t);
                    foreach(var candidate in pending.Where(x=>x.ExpiresAt<=now))
                    {
                        await expiry.ExpireAsync(candidate,now,t);
                        var recipients=candidate.OwnerId is Guid owner ? new[]{owner,candidate.RegisteredBy}.Distinct().ToArray() : new[]{candidate.RegisteredBy};
                        await outbox.AppendAsync(OutboxProducer.Reservations,connection,Tx,new(Guid.NewGuid(),OutboxEventType.ReservationExpired,now,candidate.Id,actor.CorrelationId,new(RoomId:room),recipients),t);
                        await audit.AppendSuccessAsync(new(null,AuditRole.SYSTEM,AuditAction.RESERVATION_EXPIRED,candidate.Id,actor.CorrelationId),t);
                    }
                    result=await work(now,t);
                    if(result.Status is not (200 or 201))throw new OperationalRejected(result);
                    await audit.AppendSuccessAsync(new(actor.Id,Enum.Parse<AuditRole>(actor.Role),AuditAction.RESOURCE_CHANGED,result.Incident?.Id??result.Block?.Id??room,actor.CorrelationId),t);
                    await Save(actor.Id,operation,key,fingerprint,result,now,t);
                },ct);
                return result;
            }
            catch(OperationalRejected e){return e.Result;}
            catch(InventoryException e) when(e.Status is 404 or 409){return new(e.Status);}
            catch(PostgresException e) when(e.SqlState is "40001" or "40P01" or "55P03")
            {if(attempt==2)return new(503);await Task.Delay(Random.Shared.Next(20,81),ct);}
        }
        return new(503);
    }
    public Task<OperationalPage<IncidentView>> IncidentsAsync(int page,int size,string? status,Guid? roomId,CancellationToken ct)=>store.ListIncidentsAsync(page,size,status,roomId,ct);
    public Task<OperationalPage<BlockView>> BlocksAsync(Guid roomId,int page,int size,CancellationToken ct)=>store.ListBlocksAsync(roomId,page,size,ct);
    private async Task<DateTimeOffset> Now(CancellationToken ct){await using var cmd=new NpgsqlCommand("SELECT clock_timestamp()",connection,Tx);return new DateTimeOffset(DateTime.SpecifyKind((DateTime)(await cmd.ExecuteScalarAsync(ct))!,DateTimeKind.Utc));}
    private async Task<(byte[] Fingerprint,OperationalResult Result)?> Replay(Guid actor,string operation,Guid key,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("SELECT fingerprint,result_snapshot::text FROM identity.idempotency_records WHERE actor_id=@a AND operation_id=@o AND key=@k FOR UPDATE",connection,Tx);
        cmd.Parameters.AddWithValue("a",actor);cmd.Parameters.AddWithValue("o",operation);cmd.Parameters.AddWithValue("k",key);
        await using var reader=await cmd.ExecuteReaderAsync(ct);if(!await reader.ReadAsync(ct))return null;
        return (reader.GetFieldValue<byte[]>(0),JsonSerializer.Deserialize<OperationalResult>(reader.GetString(1))??throw new InvalidOperationException("Resultado idempotente inválido."));
    }
    private async Task Claim(Guid actor,string operation,Guid key,byte[] fingerprint,Guid resource,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("INSERT INTO identity.idempotency_records(actor_id,operation_id,key,fingerprint,resource_id,result_schema_version,created_at) VALUES(@a,@o,@k,@f,@r,1,clock_timestamp())",connection,Tx);
        cmd.Parameters.AddWithValue("a",actor);cmd.Parameters.AddWithValue("o",operation);cmd.Parameters.AddWithValue("k",key);cmd.Parameters.AddWithValue("f",fingerprint);cmd.Parameters.AddWithValue("r",resource);await cmd.ExecuteNonQueryAsync(ct);
    }
    private async Task Save(Guid actor,string operation,Guid key,byte[] fingerprint,OperationalResult result,DateTimeOffset now,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("UPDATE identity.idempotency_records SET http_status=@status,result_snapshot=CAST(@snapshot AS jsonb),completed_at=@now WHERE actor_id=@a AND operation_id=@o AND key=@k AND fingerprint=@f",connection,Tx);
        cmd.Parameters.AddWithValue("a",actor);cmd.Parameters.AddWithValue("o",operation);cmd.Parameters.AddWithValue("k",key);cmd.Parameters.AddWithValue("f",fingerprint);
        cmd.Parameters.AddWithValue("status",result.Status);cmd.Parameters.AddWithValue("snapshot",JsonSerializer.Serialize(result));cmd.Parameters.AddWithValue("now",now);await cmd.ExecuteNonQueryAsync(ct);
    }
    private sealed class OperationalRejected(OperationalResult result):Exception { public OperationalResult Result {get;}=result; }
}
