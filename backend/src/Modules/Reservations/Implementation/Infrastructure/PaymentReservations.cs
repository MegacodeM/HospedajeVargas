using Hv.Reservations.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hv.Reservations.Infrastructure;

public sealed class PaymentReservations(ReservationDb db) : IPaymentReservations
{
    public Task<Guid?> FindRoomAsync(Guid id, CancellationToken ct) =>
        db.Database.SqlQuery<Guid?>($"""SELECT room_id AS "Value" FROM reservations.reservations WHERE id={id}""").SingleOrDefaultAsync(ct);

    public async Task<PayableReservation?> GetAsync(Guid id, bool forUpdate, CancellationToken ct)
    {
        if (forUpdate) return (await db.Database.SqlQuery<PayableReservation>($"""
          SELECT id AS "Id",room_id AS "RoomId",owner_id AS "OwnerId",registered_by AS "RegisteredBy",code AS "Code",
          lower(period) AS "Arrival",upper(period) AS "Departure",guests AS "Guests",channel AS "Channel",status AS "Status",
          total AS "Total",currency AS "Currency",policy_version AS "PolicyVersion",expires_at AS "ExpiresAt",version AS "Version"
          FROM reservations.reservations WHERE id={id} FOR UPDATE
          """).ToListAsync(ct)).SingleOrDefault();
        return await db.Database.SqlQuery<PayableReservation>($"""
          SELECT id AS "Id",room_id AS "RoomId",owner_id AS "OwnerId",registered_by AS "RegisteredBy",code AS "Code",
          lower(period) AS "Arrival",upper(period) AS "Departure",guests AS "Guests",channel AS "Channel",status AS "Status",
          total AS "Total",currency AS "Currency",policy_version AS "PolicyVersion",expires_at AS "ExpiresAt",version AS "Version"
          FROM reservations.reservations WHERE id={id}
          """).SingleOrDefaultAsync(ct);
    }

    public Task<bool> HasActiveAllocationAsync(Guid id, CancellationToken ct) =>
        db.Database.SqlQuery<bool>($"""SELECT EXISTS(SELECT FROM reservations.room_allocations WHERE reservation_id={id} AND active) AS "Value" """).SingleAsync(ct);

    public async Task ConfirmAsync(PayableReservation reservation, Guid actor, DateTimeOffset now, CancellationToken ct)
    {
        var affected = await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE reservations.reservations SET status='CONFIRMADA',version=version+1 WHERE id={reservation.Id} AND status='PENDIENTE' AND expires_at>{now}", ct);
        if (affected != 1) throw new InvalidOperationException("La reserva no está vigente bajo bloqueo.");
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at,actor_id) VALUES({Guid.NewGuid()},{reservation.Id},{reservation.Version+1},'PENDIENTE','CONFIRMADA',{now},{actor})", ct);
    }
    public async Task CancelAsync(PayableReservation reservation,Guid actor,string reasonCode,string? reason,DateTimeOffset now,CancellationToken ct)
    {
        var changed=await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE reservations.reservations SET status='CANCELADA',version=version+1 WHERE id={reservation.Id} AND status={reservation.Status}",ct);
        if(changed!=1)throw new InvalidOperationException("La reserva cambió bajo bloqueo.");
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at,actor_id,reason_code,reason) VALUES({Guid.NewGuid()},{reservation.Id},{reservation.Version+1},{reservation.Status},'CANCELADA',{now},{actor},{reasonCode},{reason})",ct);
    }
}
