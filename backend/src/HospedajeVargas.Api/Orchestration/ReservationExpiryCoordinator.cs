using Hv.BuildingBlocks.Events;
using Hv.BuildingBlocks.Transactions;
using Hv.Reporting.Contracts;
using Hv.Reservations.Application;
using Hv.Rooms.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
namespace HospedajeVargas.Api.Orchestration;
public sealed class ReservationExpiryCoordinator(NpgsqlConnection connection,DbContext[] contexts,IRoomsFacade rooms,IExpiryStore store,
    IAuditWriter audit,OutboxStore outbox) : IExpiryCoordinator
{
    public async Task<int> ExpireRoomAsync(Guid room,CancellationToken ct)
    {
        if(connection.State!=System.Data.ConnectionState.Open) await connection.OpenAsync(ct);var count=0;
        await SharedUnitOfWork.ExecuteAsync(connection,contexts,async t=>
        {
            await rooms.LockInventoryAsync([room],t);
            var candidates=await store.LockPendingAsync(room,t);var now=await store.EffectiveNowAsync(t);
            foreach(var candidate in candidates.Where(x=>x.ExpiresAt<=now))
            {
                await store.ExpireAsync(candidate,now,t);var correlation=Guid.NewGuid();
                var tx=(NpgsqlTransaction)contexts[0].Database.CurrentTransaction!.GetDbTransaction();
                var recipients=candidate.OwnerId is Guid owner ? new[]{owner,candidate.RegisteredBy}.Distinct().ToArray() : new[]{candidate.RegisteredBy};
                await outbox.AppendAsync(OutboxProducer.Reservations,connection,tx,new(Guid.NewGuid(),OutboxEventType.ReservationExpired,
                    now,candidate.Id,correlation,new(RoomId:room),recipients),t);
                await audit.AppendSuccessAsync(new(null,AuditRole.SYSTEM,AuditAction.RESERVATION_EXPIRED,candidate.Id,correlation),t);
                count++;
            }
        },ct);
        return count;
    }
}
