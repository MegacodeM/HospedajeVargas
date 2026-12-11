using System.Globalization;
using Hv.Reservations.Application;
using Hv.Reservations.Contracts;
using Microsoft.EntityFrameworkCore;
namespace Hv.Reservations.Infrastructure;
public sealed class ReservationReadStore(ReservationDb db) : IReservationReadStore
{
    private sealed record Row(Guid Id,string Code,Guid RoomId,Guid? OwnerId,DateOnly Arrival,DateOnly Departure,int Guests,string Channel,string Status,
        decimal Total,string Currency,string PolicyVersion,DateTimeOffset ExpiresAt,long Version,DateTimeOffset? CheckedInAt,DateTimeOffset? CheckedOutAt);
    private sealed record Night(DateOnly Date,decimal Amount,string Kind);
    private IQueryable<Row> Query()=>db.Database.SqlQuery<Row>($"""
        SELECT r.id AS "Id",r.code AS "Code",r.room_id AS "RoomId",r.owner_id AS "OwnerId",lower(r.period) AS "Arrival",upper(r.period) AS "Departure",
        r.guests AS "Guests",r.channel AS "Channel",r.status AS "Status",r.total AS "Total",r.currency AS "Currency",r.policy_version AS "PolicyVersion",r.expires_at AS "ExpiresAt",r.version AS "Version",
        s.checked_in_at AS "CheckedInAt",s.checked_out_at AS "CheckedOutAt"
        FROM reservations.reservations r LEFT JOIN reservations.stays s ON s.reservation_id=r.id
        """);
    private static ReservationView View(Row row)
    {
        if((row.Status=="CHECK_IN" && (row.CheckedInAt is null || row.CheckedOutAt is not null)) ||
           (row.Status=="FINALIZADA" && (row.CheckedInAt is null || row.CheckedOutAt is null))) throw new ReservationFault(503);
        return new(row.Id,row.Code,row.RoomId,row.Arrival,row.Departure,row.Guests,row.Channel,row.Status,row.Total.ToString("F2",CultureInfo.InvariantCulture),row.Currency,row.PolicyVersion,row.ExpiresAt,row.CheckedInAt,row.CheckedOutAt,row.Version);
    }
    public async Task<ReservationPage> ListAsync(ReservationActor actor,ReservationFilter f,CancellationToken ct)
    {
        var q=Query().Where(x=>(actor.Role!="CUSTOMER" || x.OwnerId==actor.Id) && (f.Status==null || x.Status==f.Status) &&
            (f.From==null || x.Arrival>=f.From) && (f.To==null || x.Arrival<f.To) && (f.Code==null || x.Code==f.Code));
        var total=await q.CountAsync(ct);var skip=((long)f.Page-1)*f.PageSize;
        var rows=skip>=total ? [] : await q.OrderByDescending(x=>x.Arrival).ThenBy(x=>x.Id).Skip((int)skip).Take(f.PageSize).ToListAsync(ct);
        return new(rows.Select(View).ToList(),f.Page,f.PageSize,total);
    }
    public async Task<ReservationDetail?> DetailAsync(ReservationActor actor,Guid id,CancellationToken ct)
    {
        var row=await Query().SingleOrDefaultAsync(x=>x.Id==id && (actor.Role!="CUSTOMER" || x.OwnerId==actor.Id),ct);if(row==null)return null;
        var nights=await db.Database.SqlQuery<Night>($"""SELECT night_date AS "Date",amount AS "Amount",kind AS "Kind" FROM reservations.price_nights WHERE reservation_id={id}""").OrderBy(x=>x.Date).ToListAsync(ct);
        return new(View(row),nights.Select(x=>new ReservationNight(x.Date,x.Amount.ToString("F2",CultureInfo.InvariantCulture),x.Kind)).ToList());
    }
}
