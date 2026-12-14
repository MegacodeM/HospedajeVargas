using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Hv.Billing.Application;
using Hv.Billing.Contracts;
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

// The host coordinates modules; all business writes remain in their owning stores.
public sealed class PaymentCoordinator(NpgsqlConnection connection, DbContext[] contexts, IIdentityFacade identity,
    IRoomsFacade rooms, IPaymentReservations reservations, IPaymentStore payments, IExpiryStore expiry,IOperationalStore operational,
    IAuditWriter audit, OutboxStore outbox, bool academicDemoEnabled) : IPayments
{
    private const string Operation = "reservation.payment.create";
    private NpgsqlTransaction Tx => (NpgsqlTransaction)contexts[0].Database.CurrentTransaction!.GetDbTransaction();
    private static bool Authorized(PaymentActor actor,PayableReservation r) =>
        actor.Role is "ADMIN" or "RECEPTIONIST" || (actor.Role=="CUSTOMER" && r.OwnerId==actor.Id);
    private static PaymentReservation Project(PayableReservation r,string status,long version) => new(r.Id,r.Code,r.RoomId,r.Arrival,r.Departure,
        r.Guests,r.Channel,status,r.Total.ToString("F2",CultureInfo.InvariantCulture),r.Currency,r.PolicyVersion,r.ExpiresAt,null,null,version);

    public async Task<PaymentResponse> PayAsync(PaymentActor actor,Guid reservationId,Guid key,SimulatePayment input,CancellationToken ct)
    {
        if (!academicDemoEnabled) return new(503);
        if (reservationId==Guid.Empty || key==Guid.Empty || input.Scenario is not ("STANDARD_DEMO" or "DECLINE_DEMO")) return new(400);
        var fingerprint=SHA256.HashData(Encoding.UTF8.GetBytes($"v1:{reservationId:D}:{input.Scenario}"));
        for(var attempt=0;attempt<3;attempt++)
        {
            try { return await AttemptAsync(actor,reservationId,key,input.Scenario,fingerprint,ct); }
            catch(PostgresException e) when(e.SqlState is "40001" or "40P01" or "55P03")
            { if(attempt==2) return new(503); await Task.Delay(Random.Shared.Next(20,81),ct); }
            catch(InvalidOperationException e) when(e.InnerException is PostgresException { SqlState: "55P03" })
            { if(attempt==2) return new(503); await Task.Delay(Random.Shared.Next(20,81),ct); }
        }
        return new(503);
    }
    private async Task<PaymentResponse> AttemptAsync(PaymentActor actor,Guid reservationId,Guid key,string scenario,byte[] fingerprint,CancellationToken ct)
    {
        var room=await reservations.FindRoomAsync(reservationId,ct);if(room is null)return new(404);
        if(connection.State!=System.Data.ConnectionState.Open)await connection.OpenAsync(ct);
        PaymentResponse result=new(503);
        await SharedUnitOfWork.ExecuteAsync(connection,contexts,async t=>
        {
            await using(var limits=new NpgsqlCommand("SET LOCAL lock_timeout='2s'; SET LOCAL statement_timeout='5s'",connection,Tx)) await limits.ExecuteNonQueryAsync(t);
            await identity.LockAccountsAsync([actor.Id],t);
            var session=await identity.ValidateSessionAsync(actor.Id,actor.SessionId,t);
            if(session is null){result=new(401);return;}
            if(session.Role!=actor.Role || actor.Role is not ("ADMIN" or "RECEPTIONIST" or "CUSTOMER")){result=new(403);return;}
            await rooms.LockInventoryAsync([room.Value],t);
            var r=await reservations.GetAsync(reservationId,true,t);
            if(r is null || r.RoomId!=room || !Authorized(actor,r)){result=new(404);return;}
            await operational.LockAsync(r.RoomId,t);
            var existing=await ReplayAsync(actor.Id,key,t);
            if(existing is not null)
            {
                result=CryptographicOperations.FixedTimeEquals(existing.Value.Fingerprint,fingerprint)
                    ? existing.Value.Result with { Replay=true } : new(409,Code:"IDEMPOTENCY_KEY_REUSED");
                return;
            }
            session=await identity.ValidateSessionAsync(actor.Id,actor.SessionId,t);
            if(session is null){result=new(401);return;}
            if(session.Role!=actor.Role){result=new(403);return;}
            if(r.Status!="PENDIENTE"){result=new(409,Code:r.Status=="EXPIRADA"?"RESERVATION_EXPIRED":null);return;}
            if(!await reservations.HasActiveAllocationAsync(r.Id,t)){result=new(503);return;}
            await ClaimAsync(actor.Id,key,fingerprint,r.Id,t);
            // Re-read immediately before the sensitive change, after every lock including idempotency.
            var now=await expiry.EffectiveNowAsync(t);
            if(now>=r.ExpiresAt)
            {
                await expiry.ExpireAsync(new(r.Id,r.RoomId,r.OwnerId,r.RegisteredBy,r.ExpiresAt,r.Version),now,t);
                await AppendEvent(r,actor,OutboxEventType.ReservationExpired,now,t);
                await audit.AppendSuccessAsync(new(actor.Id,Enum.Parse<AuditRole>(actor.Role),AuditAction.RESERVATION_EXPIRED,r.Id,actor.CorrelationId),t);
                result=new(409,Code:"RESERVATION_EXPIRED");await SaveAsync(actor.Id,key,fingerprint,r.Id,result,now,t);return;
            }
            if(!await operational.AllowsExistingReservationAsync(r.Id,r.RoomId,r.Arrival,r.Departure,now,t))
            {
                result=new(409,Code:"ROOM_UNAVAILABLE");await SaveAsync(actor.Id,key,fingerprint,r.Id,result,now,t);return;
            }
            var status=scenario=="STANDARD_DEMO"?"APROBADO":"RECHAZADO";var id=Guid.NewGuid();
            await payments.InsertAsync(id,r.Id,r.Total,r.Currency,status,scenario,now,actor.Id,t);
            if(status=="APROBADO")
            {
                await reservations.ConfirmAsync(r,actor.Id,now,t);
                await AppendEvent(r,actor,OutboxEventType.ReservationConfirmed,now,t);
            }
            await audit.AppendSuccessAsync(new(actor.Id,Enum.Parse<AuditRole>(actor.Role),AuditAction.RESOURCE_CHANGED,r.Id,actor.CorrelationId),t);
            var payment=new PaymentView(id,r.Id,status,r.Total.ToString("F2",CultureInfo.InvariantCulture),r.Currency,now,null,"DEMOSTRACIÓN — sin validez fiscal");
            result=new(201,new(payment,Project(r,status=="APROBADO"?"CONFIRMADA":"PENDIENTE",r.Version+(status=="APROBADO"?1:0))));
            await SaveAsync(actor.Id,key,fingerprint,r.Id,result,now,t);
        },ct);
        return result;
    }
    private async Task AppendEvent(PayableReservation r,PaymentActor actor,OutboxEventType type,DateTimeOffset now,CancellationToken ct)
    {
        var recipients=r.OwnerId is Guid owner ? new[]{owner,r.RegisteredBy}.Distinct().ToArray() : new[]{r.RegisteredBy};
        await outbox.AppendAsync(OutboxProducer.Reservations,connection,Tx,new(Guid.NewGuid(),type,now,r.Id,actor.CorrelationId,new(RoomId:r.RoomId),recipients),ct);
    }
    private async Task<(byte[] Fingerprint,PaymentResponse Result)?> ReplayAsync(Guid actor,Guid key,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("SELECT fingerprint,result_snapshot::text FROM identity.idempotency_records WHERE actor_id=@a AND operation_id=@o AND key=@k FOR UPDATE",connection,Tx);
        cmd.Parameters.AddWithValue("a",actor);cmd.Parameters.AddWithValue("o",Operation);cmd.Parameters.AddWithValue("k",key);
        await using var reader=await cmd.ExecuteReaderAsync(ct);if(!await reader.ReadAsync(ct))return null;
        return (reader.GetFieldValue<byte[]>(0),JsonSerializer.Deserialize<PaymentResponse>(reader.GetString(1)) ?? throw new InvalidOperationException("Resultado idempotente inválido."));
    }
    private async Task ClaimAsync(Guid actor,Guid key,byte[] fingerprint,Guid resource,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("""
            INSERT INTO identity.idempotency_records(actor_id,operation_id,key,fingerprint,resource_id,result_schema_version,created_at)
            VALUES(@a,@o,@k,@f,@r,1,clock_timestamp())
            """,connection,Tx);
        cmd.Parameters.AddWithValue("a",actor);cmd.Parameters.AddWithValue("o",Operation);cmd.Parameters.AddWithValue("k",key);
        cmd.Parameters.AddWithValue("f",fingerprint);cmd.Parameters.AddWithValue("r",resource);await cmd.ExecuteNonQueryAsync(ct);
    }
    private async Task SaveAsync(Guid actor,Guid key,byte[] fingerprint,Guid resource,PaymentResponse result,DateTimeOffset now,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("""
            UPDATE identity.idempotency_records SET http_status=@status,result_snapshot=CAST(@snapshot AS jsonb),completed_at=@now
            WHERE actor_id=@a AND operation_id=@o AND key=@k AND fingerprint=@f AND resource_id=@r
            """,connection,Tx);
        cmd.Parameters.AddWithValue("a",actor);cmd.Parameters.AddWithValue("o",Operation);cmd.Parameters.AddWithValue("k",key);
        cmd.Parameters.AddWithValue("f",fingerprint);cmd.Parameters.AddWithValue("r",resource);cmd.Parameters.AddWithValue("status",result.Status);
        cmd.Parameters.AddWithValue("snapshot",JsonSerializer.Serialize(result));cmd.Parameters.AddWithValue("now",now);await cmd.ExecuteNonQueryAsync(ct);
    }
    public async Task<PaymentPage?> ListAsync(PaymentActor actor,Guid id,int page,int size,CancellationToken ct)
    {
        var r=await reservations.GetAsync(id,false,ct);if(r is null || !Authorized(actor,r))return null;
        return await payments.ListAsync(id,page,size,ct);
    }
    public async Task<PaymentView?> GetAsync(PaymentActor actor,Guid id,Guid paymentId,CancellationToken ct)
    {
        var r=await reservations.GetAsync(id,false,ct);if(r is null || !Authorized(actor,r))return null;
        return await payments.GetAsync(id,paymentId,ct);
    }
}
