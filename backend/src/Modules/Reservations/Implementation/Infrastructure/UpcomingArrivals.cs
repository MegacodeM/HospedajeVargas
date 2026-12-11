using Hv.Reservations.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hv.Reservations.Infrastructure;
public sealed class UpcomingArrivals(ReservationDb db) : IUpcomingArrivals
{
    private sealed record Row(Guid RoomId,DateOnly Arrival);
    public async Task<IReadOnlyDictionary<Guid,DateOnly>> GetAsync(IReadOnlyCollection<Guid> roomIds,CancellationToken ct)
    {
        if(roomIds.Count==0)return new Dictionary<Guid,DateOnly>();
        var ids=roomIds.ToArray();
        var rows=await db.Database.SqlQuery<Row>($"""
          SELECT room_id AS "RoomId",min(lower(period)) AS "Arrival" FROM reservations.reservations
          WHERE room_id=ANY({ids}) AND status IN ('PENDIENTE','CONFIRMADA')
            AND lower(period)>=(clock_timestamp() AT TIME ZONE 'America/Lima')::date
            AND (status<>'PENDIENTE' OR expires_at>clock_timestamp()) GROUP BY room_id
          """).ToListAsync(ct);
        return rows.ToDictionary(x=>x.RoomId,x=>x.Arrival);
    }
}
