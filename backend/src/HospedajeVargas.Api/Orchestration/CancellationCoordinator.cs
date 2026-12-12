using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Hv.Billing.Application;
using Hv.BuildingBlocks.Events;
using Hv.BuildingBlocks.Transactions;
using Hv.Identity.Contracts;
using Hv.Reporting.Contracts;
using Hv.Reservations.Application;
using Hv.Reservations.Contracts;
using Hv.Rooms.Contracts;
using Hv.Website.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace HospedajeVargas.Api.Orchestration;

public sealed class UnavailableCriticalIncident : ICriticalIncidentQuery
{
    public Task LockAsync(Guid incidentId,Guid roomId,CancellationToken ct)=>Task.CompletedTask;
    public Task<bool?> AffectsAsync(Guid incidentId,Guid roomId,DateOnly arrival,DateOnly departure,DateTimeOffset now,CancellationToken ct)=>Task.FromResult<bool?>(null);
}

public sealed class CancellationCoordinator(NpgsqlConnection connection,DbContext[] contexts,IIdentityFacade identity,IRoomsFacade rooms,
    IPaymentReservations reservations,IPaymentStore payments,IExpiryStore expiry,IWebsiteFacade website,ICriticalIncidentQuery incidents,ICancellationRules rules,IStayStore stays,
    IAuditWriter audit,OutboxStore outbox) : IReservationCancellation
{
    private NpgsqlTransaction Tx=>(NpgsqlTransaction)contexts[0].Database.CurrentTransaction!.GetDbTransaction();
    private static bool Authorized(ReservationActor actor,PayableReservation r)=>actor.Role is "ADMIN" or "RECEPTIONIST" || (actor.Role=="CUSTOMER" && r.OwnerId==actor.Id);
    private static ReservationView View(PayableReservation r)=>new(r.Id,r.Code,r.RoomId,r.Arrival,r.Departure,r.Guests,r.Channel,"CANCELADA",
        r.Total.ToString("F2",CultureInfo.InvariantCulture),r.Currency,r.PolicyVersion,r.ExpiresAt,null,null,r.Version+1);

    public async Task<CancellationResult> CancelAsync(ReservationActor actor,Guid id,Guid key,string operation,bool confirmed,string? reason,Guid? incidentId,CancellationToken ct)
    {
        if(id==Guid.Empty || key==Guid.Empty || operation is not ("cancel" or "no-show" or "critical"))return new(400);
        var normalized=reason?.Trim();if(normalized?.Length>500)return new(400);
        if(operation=="cancel" && !confirmed)return new(400);
        if((operation!="cancel" || actor.Role!="CUSTOMER") && string.IsNullOrWhiteSpace(normalized))return new(400);
        if(operation=="critical" && (incidentId is null || incidentId==Guid.Empty))return new(400);
        if(operation=="no-show" && actor.Role is not ("ADMIN" or "RECEPTIONIST"))return new(403);
        if(operation=="critical" && actor.Role!="ADMIN")return new(403);
        var fingerprint=SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new {v=1,id,operation,confirmed,reason=normalized,incidentId})));
        for(var attempt=0;attempt<3;attempt++)
        {
            try{return await Attempt(actor,id,key,operation,normalized,incidentId,fingerprint,ct);}
            catch(CancellationCutoff){return new(409);}
            catch(PostgresException e) when(e.SqlState is "40001" or "40P01" or "55P03")
            {if(attempt==2)return new(503);await Task.Delay(Random.Shared.Next(20,81),ct);}
        }
        return new(503);
    }
    private async Task<CancellationResult> Attempt(ReservationActor actor,Guid id,Guid key,string operation,string? reason,Guid? incidentId,byte[] fingerprint,CancellationToken ct)
    {
        var room=await reservations.FindRoomAsync(id,ct);if(room is null)return new(404);
        if(connection.State!=System.Data.ConnectionState.Open)await connection.OpenAsync(ct);
        var result=new CancellationResult(503);var operationId="reservation."+operation;
        await SharedUnitOfWork.ExecuteAsync(connection,contexts,async t=>
        {
            await using(var limits=new NpgsqlCommand("SET LOCAL lock_timeout='2s'; SET LOCAL statement_timeout='5s'",connection,Tx))await limits.ExecuteNonQueryAsync(t);
            await identity.LockAccountsAsync([actor.Id],t);var session=await identity.ValidateSessionAsync(actor.Id,actor.SessionId,t);
            if(session is null){result=new(401);return;}
            if(session.Role!=actor.Role || actor.Role is not ("ADMIN" or "RECEPTIONIST" or "CUSTOMER")){result=new(403);return;}
            await rooms.LockInventoryAsync([room.Value],t);
            var r=await reservations.GetAsync(id,true,t);
            if(r is null || r.RoomId!=room || !Authorized(actor,r)){result=new(404);return;}
            var stay=await stays.GetAsync(r.Id,true,t);
            if(operation=="critical")await incidents.LockAsync(incidentId!.Value,r.RoomId,t);
            var payment=await payments.LockApprovedAsync(id,t);
            var replay=await Replay(actor.Id,operationId,key,t);
            if(replay is not null)
            {
                result=CryptographicOperations.FixedTimeEquals(replay.Value.Fingerprint,fingerprint)?replay.Value.Result with {Replay=true}:new(409,Code:"IDEMPOTENCY_KEY_REUSED");return;
            }
            session=await identity.ValidateSessionAsync(actor.Id,actor.SessionId,t);
            if(session is null){result=new(401);return;}if(session.Role!=actor.Role){result=new(403);return;}
            if(r.Status is not ("PENDIENTE" or "CONFIRMADA")){result=new(409,Code:r.Status=="EXPIRADA"?"RESERVATION_EXPIRED":null);return;}
            if(stay is not null){result=new(503);return;}
            if(!await reservations.HasActiveAllocationAsync(r.Id,t) || (r.Status=="CONFIRMADA" && payment is null) || (r.Status=="PENDIENTE" && payment is not null)){result=new(503);return;}
            var policy=await website.HistoricalCancellationPolicyAsync(r.PolicyVersion,t);
            if(policy is null || policy.Rule!="BEFORE_CHECK_IN_TIME"){result=new(503);return;}
            var now=await expiry.EffectiveNowAsync(t);
            if(r.Status=="PENDIENTE" && now>=r.ExpiresAt)
            {
                await Claim(actor.Id,operationId,key,fingerprint,id,t);now=await expiry.EffectiveNowAsync(t);
                await expiry.ExpireAsync(new(r.Id,r.RoomId,r.OwnerId,r.RegisteredBy,r.ExpiresAt,r.Version),now,t);
                await Event(r,actor,OutboxEventType.ReservationExpired,now,t);await Audit(actor,r.Id,t,AuditAction.RESERVATION_EXPIRED);
                result=new(409,Code:"RESERVATION_EXPIRED");await Save(actor.Id,operationId,key,fingerprint,result,now,t);return;
            }
            if(operation=="no-show" && (r.Status!="CONFIRMADA" || !rules.NoShowAllowed(now,r.Arrival))){result=new(409);return;}
            if(operation=="cancel" && !rules.BeforeCheckIn(now,r.Arrival,policy.CheckInFrom)){result=new(409);return;}
            if(operation=="critical")
            {
                var affects=await incidents.AffectsAsync(incidentId!.Value,r.RoomId,r.Arrival,r.Departure,now,t);
                if(affects is null){result=new(503);return;}if(!affects.Value){result=new(409);return;}
            }
            await Claim(actor.Id,operationId,key,fingerprint,id,t);
            now=await expiry.EffectiveNowAsync(t);
            if(r.Status=="PENDIENTE" && now>=r.ExpiresAt)
            {
                await expiry.ExpireAsync(new(r.Id,r.RoomId,r.OwnerId,r.RegisteredBy,r.ExpiresAt,r.Version),now,t);
                await Event(r,actor,OutboxEventType.ReservationExpired,now,t);await Audit(actor,r.Id,t,AuditAction.RESERVATION_EXPIRED);
                result=new(409,Code:"RESERVATION_EXPIRED");await Save(actor.Id,operationId,key,fingerprint,result,now,t);return;
            }
            // A cutoff can be reached while acquiring the idempotency key.
            if(operation=="cancel" && !rules.BeforeCheckIn(now,r.Arrival,policy.CheckInFrom))throw new CancellationCutoff();
            var code=operation switch {"no-show"=>"NO_SHOW","critical"=>"CRITICAL_INCIDENT",_=>"CANCELLATION"};
            if(payment is not null)
            {
                await payments.ReverseAsync(payment,actor.Id,code,now,t);
                await audit.AppendSuccessAsync(new(actor.Id,Enum.Parse<AuditRole>(actor.Role),AuditAction.PAYMENT_REVERSED,payment.Id,actor.CorrelationId),t);
            }
            await reservations.CancelAsync(r,actor.Id,code,reason,now,t);
            await Event(r,actor,OutboxEventType.ReservationCancelled,now,t);await Audit(actor,r.Id,t);
            result=new(200,View(r));await Save(actor.Id,operationId,key,fingerprint,result,now,t);
        },ct);
        return result;
    }
    private Task Audit(ReservationActor actor,Guid id,CancellationToken ct,AuditAction action=AuditAction.RESOURCE_CHANGED)=>audit.AppendSuccessAsync(new(actor.Id,Enum.Parse<AuditRole>(actor.Role),action,id,actor.CorrelationId),ct);
    private async Task Event(PayableReservation r,ReservationActor actor,OutboxEventType type,DateTimeOffset now,CancellationToken ct)
    {
        var recipients=r.OwnerId is Guid owner ? new[]{owner,r.RegisteredBy}.Distinct().ToArray() : new[]{r.RegisteredBy};
        await outbox.AppendAsync(OutboxProducer.Reservations,connection,Tx,new(Guid.NewGuid(),type,now,r.Id,actor.CorrelationId,new(RoomId:r.RoomId),recipients),ct);
    }
    private async Task<(byte[] Fingerprint,CancellationResult Result)?> Replay(Guid actor,string operation,Guid key,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("SELECT fingerprint,result_snapshot::text FROM identity.idempotency_records WHERE actor_id=@a AND operation_id=@o AND key=@k FOR UPDATE",connection,Tx);
        cmd.Parameters.AddWithValue("a",actor);cmd.Parameters.AddWithValue("o",operation);cmd.Parameters.AddWithValue("k",key);
        await using var reader=await cmd.ExecuteReaderAsync(ct);if(!await reader.ReadAsync(ct))return null;
        return (reader.GetFieldValue<byte[]>(0),JsonSerializer.Deserialize<CancellationResult>(reader.GetString(1))??throw new InvalidOperationException("Resultado idempotente inválido."));
    }
    private async Task Claim(Guid actor,string operation,Guid key,byte[] fingerprint,Guid resource,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("INSERT INTO identity.idempotency_records(actor_id,operation_id,key,fingerprint,resource_id,result_schema_version,created_at) VALUES(@a,@o,@k,@f,@r,1,clock_timestamp())",connection,Tx);
        cmd.Parameters.AddWithValue("a",actor);cmd.Parameters.AddWithValue("o",operation);cmd.Parameters.AddWithValue("k",key);cmd.Parameters.AddWithValue("f",fingerprint);cmd.Parameters.AddWithValue("r",resource);await cmd.ExecuteNonQueryAsync(ct);
    }
    private async Task Save(Guid actor,string operation,Guid key,byte[] fingerprint,CancellationResult result,DateTimeOffset now,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("UPDATE identity.idempotency_records SET http_status=@status,result_snapshot=CAST(@snapshot AS jsonb),completed_at=@now WHERE actor_id=@a AND operation_id=@o AND key=@k AND fingerprint=@f",connection,Tx);
        cmd.Parameters.AddWithValue("a",actor);cmd.Parameters.AddWithValue("o",operation);cmd.Parameters.AddWithValue("k",key);cmd.Parameters.AddWithValue("f",fingerprint);
        cmd.Parameters.AddWithValue("status",result.Status);cmd.Parameters.AddWithValue("snapshot",JsonSerializer.Serialize(result));cmd.Parameters.AddWithValue("now",now);await cmd.ExecuteNonQueryAsync(ct);
    }
    private sealed class CancellationCutoff : Exception;
}
