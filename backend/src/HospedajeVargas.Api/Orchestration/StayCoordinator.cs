using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Hv.BuildingBlocks.Events;
using Hv.BuildingBlocks.Transactions;
using Hv.Identity.Contracts;
using Hv.Reporting.Contracts;
using Hv.Reservations.Application;
using Hv.Reservations.Contracts;
using Hv.Reservations.Domain;
using Hv.Rooms.Contracts;
using Hv.Website.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace HospedajeVargas.Api.Orchestration;

public sealed class StayCoordinator(NpgsqlConnection connection, DbContext[] contexts, IIdentityFacade identity,
    IRoomsFacade rooms, IStayRoomOperations roomState, IPaymentReservations reservations, IStayStore stays,
    IOperationalEligibility operational, IStayClock clock, IWebsiteFacade website, IAuditWriter audit, OutboxStore outbox) : IStayService
{
    private NpgsqlTransaction Tx => (NpgsqlTransaction)contexts[0].Database.CurrentTransaction!.GetDbTransaction();
    public async Task<StayResult> ExecuteAsync(ReservationActor actor, Guid reservationId, Guid key, bool checkIn, bool identityVerified, CancellationToken ct)
    {
        if (reservationId==Guid.Empty || key==Guid.Empty) return new(400);
        var fingerprint=SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { v=1,reservationId,checkIn,identityVerified })));
        for(var attempt=0;attempt<3;attempt++)
        {
            try { return await Attempt(actor,reservationId,key,checkIn,identityVerified,fingerprint,ct); }
            catch(StayCutoff) { return new(409); }
            catch(PostgresException e) when(e.SqlState is "40001" or "40P01" or "55P03")
            { if(attempt==2)return new(503); await Task.Delay(Random.Shared.Next(20,81),ct); }
        }
        return new(503);
    }
    private async Task<StayResult> Attempt(ReservationActor actor, Guid id, Guid key, bool checkIn, bool identityVerified, byte[] fingerprint, CancellationToken ct)
    {
        var roomId=await reservations.FindRoomAsync(id,ct); if(roomId is null)return new(404);
        if(connection.State!=System.Data.ConnectionState.Open)await connection.OpenAsync(ct);
        var result=new StayResult(503); var operation=checkIn?"stay.check-in":"stay.check-out";
        await SharedUnitOfWork.ExecuteAsync(connection,contexts,async t=>
        {
            await using(var limits=new NpgsqlCommand("SET LOCAL lock_timeout='2s'; SET LOCAL statement_timeout='5s'",connection,Tx)) await limits.ExecuteNonQueryAsync(t);
            await identity.LockAccountsAsync([actor.Id],t);
            var session=await identity.ValidateSessionAsync(actor.Id,actor.SessionId,t);
            if(session is null){result=new(401);return;}
            if(session.Role!=actor.Role || actor.Role is not ("ADMIN" or "RECEPTIONIST")){result=new(403);return;}
            await rooms.LockInventoryAsync([roomId.Value],t);
            var r=await reservations.GetAsync(id,true,t); if(r is null || r.RoomId!=roomId){result=new(404);return;}
            var stay=await stays.GetAsync(id,true,t);
            if(checkIn)await operational.LockAsync(r.RoomId,r.Arrival,r.Departure,t);
            var replay=await Replay(actor.Id,operation,key,t);
            if(replay is not null)
            {
                result=CryptographicOperations.FixedTimeEquals(replay.Value.Fingerprint,fingerprint)?replay.Value.Result with {Replay=true}:new(409,Code:"IDEMPOTENCY_KEY_REUSED");return;
            }
            if(checkIn && !identityVerified){result=new(400);return;}
            session=await identity.ValidateSessionAsync(actor.Id,actor.SessionId,t);
            if(session is null){result=new(401);return;} if(session.Role!=actor.Role){result=new(403);return;}
            var room=await roomState.GetAsync(r.RoomId,t); if(room is null){result=new(503);return;}
            if(checkIn ? r.Status!="CONFIRMADA" : r.Status!="CHECK_IN"){result=new(409);return;}
            if(!await reservations.HasActiveAllocationAsync(id,t)){result=new(503);return;}
            var now=await clock.EffectiveNowAsync(t);
            if(checkIn)
            {
                if(r.Status!="CONFIRMADA" || stay is not null || await stays.HasOpenStayAsync(r.RoomId,t) || !room.Active || room.Occupancy!="LIBRE" || room.Cleaning!="LIMPIA" || await roomState.HasOpenTaskAsync(r.RoomId,t)){result=new(409);return;}
                var policy=await website.HistoricalCancellationPolicyAsync(r.PolicyVersion,t);
                if(policy is null || policy.CheckInFrom!=new TimeOnly(14,0)){result=new(503);return;}
                if(!StayRules.CheckInAllowed(now,r.Arrival,policy.CheckInFrom)){result=new(409);return;}
                var allowed=await operational.AllowsAsync(r.RoomId,r.Arrival,r.Departure,now,t);
                if(allowed is null){result=new(503);return;} if(!allowed.Value){result=new(409);return;}
                await Claim(actor.Id,operation,key,fingerprint,id,t);
                now=await clock.EffectiveNowAsync(t);
                if(!StayRules.CheckInAllowed(now,r.Arrival,policy.CheckInFrom))throw new StayCutoff();
                await stays.CreateAsync(Guid.NewGuid(),r,actor.Id,now,t);
                await roomState.OccupyAsync(r.RoomId,t);
                result=new(200,View(r,"CHECK_IN",now,null));
            }
            else
            {
                if(r.Status!="CHECK_IN" || stay is null || stay.CheckedOutAt is not null || room.Occupancy!="OCUPADA"){result=new(409);return;}
                if(await roomState.HasOpenTaskAsync(r.RoomId,t)){result=new(503);return;}
                await Claim(actor.Id,operation,key,fingerprint,id,t);
                now=await clock.EffectiveNowAsync(t); if(now<stay.CheckedInAt)throw new StayCutoff();
                await stays.CloseAsync(stay,r,actor.Id,now,t);
                await roomState.ReleaseAsync(r.RoomId,t);
                var taskId=Guid.NewGuid();
                await roomState.CreateCleaningTaskAsync(taskId,stay.Id,r.RoomId,now,t);
                var recipients=r.OwnerId is Guid owner ? new[]{owner,r.RegisteredBy}.Distinct().ToArray() : new[]{r.RegisteredBy};
                await outbox.AppendAsync(OutboxProducer.Reservations,connection,Tx,new(Guid.NewGuid(),OutboxEventType.StayCheckedOut,now,r.Id,actor.CorrelationId,new(RoomId:r.RoomId),recipients),t);
                result=new(200,View(r,"FINALIZADA",stay.CheckedInAt,now),taskId);
            }
            await audit.AppendSuccessAsync(new(actor.Id,Enum.Parse<AuditRole>(actor.Role),AuditAction.RESOURCE_CHANGED,r.Id,actor.CorrelationId),t);
            await Save(actor.Id,operation,key,fingerprint,result,now,t);
        },ct);
        return result;
    }
    private static ReservationView View(PayableReservation r,string status,DateTimeOffset? arrival,DateTimeOffset? departure)=>
        new(r.Id,r.Code,r.RoomId,r.Arrival,r.Departure,r.Guests,r.Channel,status,r.Total.ToString("F2",CultureInfo.InvariantCulture),r.Currency,r.PolicyVersion,r.ExpiresAt,arrival,departure,r.Version+1);
    private async Task<(byte[] Fingerprint,StayResult Result)?> Replay(Guid actor,string operation,Guid key,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("SELECT fingerprint,result_snapshot::text FROM identity.idempotency_records WHERE actor_id=@a AND operation_id=@o AND key=@k FOR UPDATE",connection,Tx);
        cmd.Parameters.AddWithValue("a",actor);cmd.Parameters.AddWithValue("o",operation);cmd.Parameters.AddWithValue("k",key);
        await using var reader=await cmd.ExecuteReaderAsync(ct);if(!await reader.ReadAsync(ct))return null;
        return (reader.GetFieldValue<byte[]>(0),JsonSerializer.Deserialize<StayResult>(reader.GetString(1))??throw new InvalidOperationException("Resultado idempotente inválido."));
    }
    private async Task Claim(Guid actor,string operation,Guid key,byte[] fingerprint,Guid resource,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("INSERT INTO identity.idempotency_records(actor_id,operation_id,key,fingerprint,resource_id,result_schema_version,created_at) VALUES(@a,@o,@k,@f,@r,1,clock_timestamp())",connection,Tx);
        cmd.Parameters.AddWithValue("a",actor);cmd.Parameters.AddWithValue("o",operation);cmd.Parameters.AddWithValue("k",key);cmd.Parameters.AddWithValue("f",fingerprint);cmd.Parameters.AddWithValue("r",resource);await cmd.ExecuteNonQueryAsync(ct);
    }
    private async Task Save(Guid actor,string operation,Guid key,byte[] fingerprint,StayResult result,DateTimeOffset now,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("UPDATE identity.idempotency_records SET http_status=@status,result_snapshot=CAST(@snapshot AS jsonb),completed_at=@now WHERE actor_id=@a AND operation_id=@o AND key=@k AND fingerprint=@f",connection,Tx);
        cmd.Parameters.AddWithValue("a",actor);cmd.Parameters.AddWithValue("o",operation);cmd.Parameters.AddWithValue("k",key);cmd.Parameters.AddWithValue("f",fingerprint);
        cmd.Parameters.AddWithValue("status",result.Status);cmd.Parameters.AddWithValue("snapshot",JsonSerializer.Serialize(result));cmd.Parameters.AddWithValue("now",now);await cmd.ExecuteNonQueryAsync(ct);
    }
    private sealed class StayCutoff : Exception;
}

public sealed class DatabaseStayClock(IExpiryStore clock) : IStayClock
{
    public Task<DateTimeOffset> EffectiveNowAsync(CancellationToken ct)=>clock.EffectiveNowAsync(ct);
}
