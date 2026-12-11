using Hv.Reservations.Contracts;
using Microsoft.EntityFrameworkCore;
namespace Hv.Reservations.Infrastructure;
public sealed class ReservationCommitments(ReservationDb db) : IReservationCommitments
{
    public Task<bool> HasActiveAsync(Guid roomId,CancellationToken ct)
    {
        if(db.Database.CurrentTransaction is null) throw new InvalidOperationException("Se requiere una transacción compartida.");
        return db.Database.SqlQuery<bool>($"""SELECT EXISTS(SELECT FROM reservations.room_allocations a WHERE a.room_id={roomId} AND a.active AND (a.reservation_status='CHECK_IN' OR upper(a.period)>(clock_timestamp() AT TIME ZONE 'America/Lima')::date)) AS "Value" """).SingleAsync(ct);
    }
}
