using Hv.Reservations.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hv.Reservations.Infrastructure;

public sealed class StayStore(ReservationDb db) : IStayStore
{
    public async Task<StayRecord?> GetAsync(Guid reservationId, bool forUpdate, CancellationToken ct)
    {
        if (forUpdate) return (await db.Database.SqlQuery<StayRecord>($"""
          SELECT id AS "Id",reservation_id AS "ReservationId",room_id AS "RoomId",checked_in_at AS "CheckedInAt",checked_out_at AS "CheckedOutAt"
          FROM reservations.stays WHERE reservation_id={reservationId} FOR UPDATE
          """).ToListAsync(ct)).SingleOrDefault();
        return await db.Database.SqlQuery<StayRecord>($"""
          SELECT id AS "Id",reservation_id AS "ReservationId",room_id AS "RoomId",checked_in_at AS "CheckedInAt",checked_out_at AS "CheckedOutAt"
          FROM reservations.stays WHERE reservation_id={reservationId}
          """).SingleOrDefaultAsync(ct);
    }
    public Task<bool> HasOpenStayAsync(Guid roomId, CancellationToken ct) =>
        db.Database.SqlQuery<bool>($"""SELECT EXISTS(SELECT FROM reservations.stays WHERE room_id={roomId} AND checked_out_at IS NULL) AS "Value" """).SingleAsync(ct);
    public async Task CreateAsync(Guid stayId, PayableReservation r, Guid actor, DateTimeOffset now, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO reservations.stays(id,reservation_id,room_id,checked_in_at,checked_in_by) VALUES({stayId},{r.Id},{r.RoomId},{now},{actor})",ct);
        await Transition(r, actor, now, "CHECK_IN", ct);
    }
    public async Task CloseAsync(StayRecord stay, PayableReservation r, Guid actor, DateTimeOffset now, CancellationToken ct)
    {
        var n=await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE reservations.stays SET checked_out_at={now},checked_out_by={actor} WHERE id={stay.Id} AND checked_out_at IS NULL",ct);
        if(n!=1) throw new InvalidOperationException("La estancia cambió bajo bloqueo.");
        await Transition(r, actor, now, "FINALIZADA", ct);
    }
    private async Task Transition(PayableReservation r, Guid actor, DateTimeOffset now, string next, CancellationToken ct)
    {
        var n=await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE reservations.reservations SET status={next},version=version+1 WHERE id={r.Id} AND status={r.Status}",ct);
        if(n!=1) throw new InvalidOperationException("La reserva cambió bajo bloqueo.");
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at,actor_id) VALUES({Guid.NewGuid()},{r.Id},{r.Version+1},{r.Status},{next},{now},{actor})",ct);
    }
}
