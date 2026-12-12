using Hv.Reservations.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hv.Reservations.Infrastructure;
public sealed class OperationalReservationCommitments(ReservationDb db) : IOperationalReservationCommitments
{
    public async Task<IReadOnlyList<Guid>> OverlappingAsync(Guid roomId,DateOnly start,DateOnly end,DateTimeOffset now,CancellationToken ct)=>
        await db.Database.SqlQuery<Guid>($"""
          SELECT r.id AS "Value" FROM reservations.reservations r JOIN reservations.room_allocations a ON a.reservation_id=r.id
          WHERE r.room_id={roomId} AND a.active AND (r.status<>'PENDIENTE' OR r.expires_at>{now})
            AND (a.period && daterange({start},{end},'[)') OR (r.status='CHECK_IN' AND {start}<=({now} AT TIME ZONE 'America/Lima')::date))
          ORDER BY r.id
          """).ToListAsync(ct);
    public async Task<IReadOnlyList<Guid>> AffectedAsync(Guid roomId,DateTimeOffset now,CancellationToken ct)=>
        await db.Database.SqlQuery<Guid>($"""
          SELECT r.id AS "Value" FROM reservations.reservations r JOIN reservations.room_allocations a ON a.reservation_id=r.id
          WHERE r.room_id={roomId} AND a.active AND (r.status<>'PENDIENTE' OR r.expires_at>{now})
            AND (upper(a.period)>({now} AT TIME ZONE 'America/Lima')::date OR r.status='CHECK_IN') ORDER BY r.id
          """).ToListAsync(ct);
}
