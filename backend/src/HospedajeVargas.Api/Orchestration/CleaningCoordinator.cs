using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Hv.BuildingBlocks.Events;
using Hv.BuildingBlocks.Transactions;
using Hv.Identity.Contracts;
using Hv.Reporting.Contracts;
using Hv.Reservations.Contracts;
using Hv.Rooms.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace HospedajeVargas.Api.Orchestration;

public sealed class CleaningCoordinator(NpgsqlConnection connection,DbContext[] contexts,IIdentityFacade identity,IRoomsFacade rooms,
    IStayRoomOperations roomState,ICleaningStore tasks,IUpcomingArrivals arrivals,IAuditWriter audit,OutboxStore outbox) : ICleaningService
{
    private NpgsqlTransaction Tx=>(NpgsqlTransaction)contexts[0].Database.CurrentTransaction!.GetDbTransaction();
    public async Task<CleaningPage> ListAsync(CleaningActor actor,CleaningFilter filter,bool own,CancellationToken ct)
    {
        if(filter.Page<1 || filter.PageSize is <1 or >50 || (filter.Status is not null && filter.Status is not ("PENDIENTE" or "EN_LIMPIEZA" or "COMPLETADA")))throw new InventoryException(400);
        if(own ? actor.Role!="HOUSEKEEPING" : actor.Role is not ("ADMIN" or "RECEPTIONIST"))throw new InventoryException(403);
        var rows=await tasks.ListAsync(own?actor.Id:null,filter.Status,filter.RoomId,ct);
        var upcoming=await arrivals.GetAsync(rows.Select(x=>x.RoomId).Distinct().ToArray(),ct);
        var ordered=rows.OrderBy(x=>upcoming.GetValueOrDefault(x.RoomId,DateOnly.MaxValue)).ThenBy(x=>x.CreatedAt).ThenBy(x=>x.Id).ToList();
        var skip=((long)filter.Page-1)*filter.PageSize;
        var selected=skip>=ordered.Count?[]:ordered.Skip((int)skip).Take(filter.PageSize).Select(x=>View(x,upcoming)).ToList();
        return new(selected,filter.Page,filter.PageSize,ordered.Count);
    }
    public async Task<CleaningResult> AssignAsync(CleaningActor actor,Guid taskId,AssignCleaning input,CancellationToken ct)
    {
        if(taskId==Guid.Empty || input.AssigneeId==Guid.Empty || input.Version<=0)return new(400);
        return await Run(actor,taskId,input,null,false,ct);
    }
    public async Task<CleaningResult> ExecuteAsync(CleaningActor actor,Guid taskId,Guid key,bool complete,CancellationToken ct)
    {
        if(taskId==Guid.Empty || key==Guid.Empty)return new(400);
        return await Run(actor,taskId,null,key,complete,ct);
    }
    private async Task<CleaningResult> Run(CleaningActor actor,Guid id,AssignCleaning? assignment,Guid? key,bool complete,CancellationToken ct)
    {
        var roomId=await tasks.FindRoomAsync(id,ct);if(roomId is null)return new(404);
        var operation=complete?"cleaning.complete":"cleaning.start";
        var fingerprint=SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new {v=1,id,complete})));
        for(var attempt=0;attempt<3;attempt++)
        {
            try
            {
                if(connection.State!=System.Data.ConnectionState.Open)await connection.OpenAsync(ct);
                var result=new CleaningResult(503);
                await SharedUnitOfWork.ExecuteAsync(connection,contexts,async t=>
                {
                    await using(var limits=new NpgsqlCommand("SET LOCAL lock_timeout='2s'; SET LOCAL statement_timeout='5s'",connection,Tx))await limits.ExecuteNonQueryAsync(t);
                    await identity.LockAccountsAsync(assignment is null?[actor.Id]:[actor.Id,assignment.AssigneeId],t);
                    var session=await identity.ValidateSessionAsync(actor.Id,actor.SessionId,t);
                    if(session is null){result=new(401);return;}
                    if(session.Role!=actor.Role || (assignment is null ? actor.Role!="HOUSEKEEPING" : actor.Role is not ("ADMIN" or "RECEPTIONIST"))){result=new(403);return;}
                    var worker=assignment is null?null:await identity.GetEligibleWorkerAsync(assignment.AssigneeId,t);
                    await rooms.LockInventoryAsync([roomId.Value],t);
                    var task=await tasks.GetAsync(id,true,t);if(task is null || task.RoomId!=roomId){result=new(404);return;}
                    if(assignment is null && task.AssigneeId!=actor.Id){result=new(404);return;}
                    if(key is Guid replayKey)
                    {
                        var replay=await Replay(actor.Id,operation,replayKey,t);
                        if(replay is not null){result=CryptographicOperations.FixedTimeEquals(replay.Value.Fingerprint,fingerprint)?replay.Value.Result with {Replay=true}:new(409,Code:"IDEMPOTENCY_KEY_REUSED");return;}
                    }
                    session=await identity.ValidateSessionAsync(actor.Id,actor.SessionId,t);
                    if(session is null){result=new(401);return;}if(session.Role!=actor.Role){result=new(403);return;}
                    var state=await roomState.GetAsync(roomId.Value,t);if(state is null){result=new(503);return;}
                    if(assignment is not null)
                    {
                        if(worker is null || task.Status!="PENDIENTE" || task.Version!=assignment.Version){result=new(409);return;}
                    }
                    else if(task.Status!=(complete?"EN_LIMPIEZA":"PENDIENTE") || state.Occupancy!="LIBRE" || state.Cleaning!=(complete?"EN_LIMPIEZA":"PENDIENTE")){result=new(409);return;}
                    if(key is Guid newKey)await Claim(actor.Id,operation,newKey,fingerprint,id,t);
                    var now=await Now(t);
                    if(assignment is not null)await tasks.AssignAsync(task,assignment.AssigneeId,actor.Id,now,t);
                    else await tasks.TransitionAsync(task,actor.Id,complete,now,t);
                    if(assignment is not null || complete)
                    {
                        var eventType=assignment is null?OutboxEventType.CleaningCompleted:OutboxEventType.CleaningAssigned;
                        var assignee=assignment?.AssigneeId??actor.Id;
                        await outbox.AppendAsync(OutboxProducer.Rooms,connection,Tx,new(Guid.NewGuid(),eventType,now,id,actor.CorrelationId,new(RoomId:task.RoomId,AssigneeId:assignee),[assignee]),t);
                    }
                    await audit.AppendSuccessAsync(new(actor.Id,Enum.Parse<AuditRole>(actor.Role),AuditAction.RESOURCE_CHANGED,id,actor.CorrelationId),t);
                    var updated=await tasks.GetAsync(id,false,t)??throw new InvalidOperationException("Tarea no encontrada tras actualización.");
                    var upcoming=await arrivals.GetAsync([task.RoomId],t);
                    result=new(200,View(updated,upcoming));
                    if(key is Guid saveKey)await Save(actor.Id,operation,saveKey,fingerprint,result,now,t);
                },ct);
                return result;
            }
            catch(PostgresException e) when(e.SqlState is "40001" or "40P01" or "55P03")
            {if(attempt==2)return new(503);await Task.Delay(Random.Shared.Next(20,81),ct);}
        }
        return new(503);
    }
    private static CleaningTaskView View(CleaningTaskRecord task,IReadOnlyDictionary<Guid,DateOnly> arrivals)=>
        new(task.Id,task.RoomId,task.RoomNumber,task.AssigneeId,task.Status,task.StartedAt,task.CompletedAt,arrivals.TryGetValue(task.RoomId,out var arrival)?arrival:null,task.Version);
    private async Task<DateTimeOffset> Now(CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("SELECT clock_timestamp()",connection,Tx);
        return new DateTimeOffset(DateTime.SpecifyKind((DateTime)(await cmd.ExecuteScalarAsync(ct))!,DateTimeKind.Utc));
    }
    private async Task<(byte[] Fingerprint,CleaningResult Result)?> Replay(Guid actor,string operation,Guid key,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("SELECT fingerprint,result_snapshot::text FROM identity.idempotency_records WHERE actor_id=@a AND operation_id=@o AND key=@k FOR UPDATE",connection,Tx);
        cmd.Parameters.AddWithValue("a",actor);cmd.Parameters.AddWithValue("o",operation);cmd.Parameters.AddWithValue("k",key);
        await using var reader=await cmd.ExecuteReaderAsync(ct);if(!await reader.ReadAsync(ct))return null;
        return (reader.GetFieldValue<byte[]>(0),JsonSerializer.Deserialize<CleaningResult>(reader.GetString(1))??throw new InvalidOperationException("Resultado idempotente inválido."));
    }
    private async Task Claim(Guid actor,string operation,Guid key,byte[] fingerprint,Guid resource,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("INSERT INTO identity.idempotency_records(actor_id,operation_id,key,fingerprint,resource_id,result_schema_version,created_at) VALUES(@a,@o,@k,@f,@r,1,clock_timestamp())",connection,Tx);
        cmd.Parameters.AddWithValue("a",actor);cmd.Parameters.AddWithValue("o",operation);cmd.Parameters.AddWithValue("k",key);cmd.Parameters.AddWithValue("f",fingerprint);cmd.Parameters.AddWithValue("r",resource);await cmd.ExecuteNonQueryAsync(ct);
    }
    private async Task Save(Guid actor,string operation,Guid key,byte[] fingerprint,CleaningResult result,DateTimeOffset now,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("UPDATE identity.idempotency_records SET http_status=@status,result_snapshot=CAST(@snapshot AS jsonb),completed_at=@now WHERE actor_id=@a AND operation_id=@o AND key=@k AND fingerprint=@f",connection,Tx);
        cmd.Parameters.AddWithValue("a",actor);cmd.Parameters.AddWithValue("o",operation);cmd.Parameters.AddWithValue("k",key);cmd.Parameters.AddWithValue("f",fingerprint);
        cmd.Parameters.AddWithValue("status",result.Status);cmd.Parameters.AddWithValue("snapshot",JsonSerializer.Serialize(result));cmd.Parameters.AddWithValue("now",now);await cmd.ExecuteNonQueryAsync(ct);
    }
}
