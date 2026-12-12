using System.Globalization;
using Hv.Reservations.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hv.Reservations.Infrastructure;

public sealed class OperationsBoardReservations(ReservationDb db) : IOperationsBoardReservations
{
    private sealed record Row(Guid Id,string Code,Guid RoomId,DateOnly Arrival,DateOnly Departure,int Guests,string Channel,string Status,
        decimal Total,string Currency,string PolicyVersion,DateTimeOffset ExpiresAt,DateTimeOffset? CheckedInAt,DateTimeOffset? CheckedOutAt,long Version);
    public async Task<IReadOnlyList<ReservationView>> ForRoomsAsync(IReadOnlyCollection<Guid> roomIds,DateTimeOffset asOf,CancellationToken ct)
    {
        if(roomIds.Count==0)return [];var ids=roomIds.ToArray();
        var rows=await db.Database.SqlQuery<Row>($"""
          SELECT r.id AS "Id",r.code AS "Code",r.room_id AS "RoomId",lower(r.period) AS "Arrival",upper(r.period) AS "Departure",
          r.guests AS "Guests",r.channel AS "Channel",r.status AS "Status",r.total AS "Total",r.currency AS "Currency",
          r.policy_version AS "PolicyVersion",r.expires_at AS "ExpiresAt",s.checked_in_at AS "CheckedInAt",s.checked_out_at AS "CheckedOutAt",r.version AS "Version"
          FROM reservations.reservations r LEFT JOIN reservations.stays s ON s.reservation_id=r.id
          WHERE r.room_id=ANY({ids}) AND r.status IN ('PENDIENTE','CONFIRMADA','CHECK_IN') AND (r.status<>'PENDIENTE' OR r.expires_at>{asOf})
          ORDER BY lower(r.period),r.id
          """).ToListAsync(ct);
        if(rows.Any(x=>x.Status=="CHECK_IN" && (x.CheckedInAt is null || x.CheckedOutAt is not null)))throw new ReservationFault(503);
        return rows.Select(x=>new ReservationView(x.Id,x.Code,x.RoomId,x.Arrival,x.Departure,x.Guests,x.Channel,x.Status,x.Total.ToString("F2",CultureInfo.InvariantCulture),x.Currency,x.PolicyVersion,x.ExpiresAt,x.CheckedInAt,x.CheckedOutAt,x.Version)).ToArray();
    }
}
