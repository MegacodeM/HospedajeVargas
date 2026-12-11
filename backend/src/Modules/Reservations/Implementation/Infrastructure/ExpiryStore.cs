using Hv.Reservations.Application;
using Microsoft.EntityFrameworkCore;
namespace Hv.Reservations.Infrastructure;
public sealed class ExpiryStore(ReservationDb db) : IExpiryStore
{
    public async Task<IReadOnlyList<Guid>> FindRoomsAsync(int limit,CancellationToken ct)=>
        await db.Database.SqlQuery<Guid>($"""SELECT room_id AS "Value" FROM reservations.reservations WHERE status='PENDIENTE' AND expires_at<=clock_timestamp() GROUP BY room_id ORDER BY min(expires_at),room_id LIMIT {limit}""").ToListAsync(ct);
    public async Task<IReadOnlyList<DueReservation>> LockPendingAsync(Guid room,CancellationToken ct)=>
        await db.Database.SqlQuery<DueReservation>($"""SELECT id AS "Id",room_id AS "RoomId",owner_id AS "OwnerId",registered_by AS "RegisteredBy",expires_at AS "ExpiresAt",version AS "Version" FROM reservations.reservations WHERE room_id={room} AND status='PENDIENTE' ORDER BY id FOR UPDATE""").ToListAsync(ct);
    public Task<DateTimeOffset> EffectiveNowAsync(CancellationToken ct)=>db.Database.SqlQuery<DateTimeOffset>($"""SELECT clock_timestamp() AS "Value" """).SingleAsync(ct);
    public async Task ExpireAsync(DueReservation row,DateTimeOffset now,CancellationToken ct)
    {
        var changed=await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE reservations.reservations SET status='EXPIRADA',version=version+1 WHERE id={row.Id} AND status='PENDIENTE' AND expires_at<={now}",ct);
        if(changed!=1) throw new InvalidOperationException("La reserva cambió bajo bloqueo.");
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at,actor_id,reason_code) VALUES({Guid.NewGuid()},{row.Id},{row.Version+1},'PENDIENTE','EXPIRADA',{now},NULL,'EXPIRED')",ct);
    }
}
