using System.Globalization;
using Hv.Reservations.Application;
using Hv.Reservations.Contracts;
using Microsoft.EntityFrameworkCore;
namespace Hv.Reservations.Infrastructure;
public sealed class ReservationCreateStore(ReservationDb db) : IReservationCreateStore
{
    public Task<bool> OverlapsAsync(Guid room,DateOnly arrival,DateOnly departure,CancellationToken ct)=>db.Database.SqlQuery<bool>($"""
        SELECT (EXISTS(SELECT FROM reservations.room_allocations WHERE room_id={room} AND active AND period && daterange({arrival},{departure},'[)'))
          OR ({arrival}=(clock_timestamp() AT TIME ZONE 'America/Lima')::date AND EXISTS(SELECT FROM reservations.stays WHERE room_id={room} AND checked_out_at IS NULL))) AS "Value"
        """).SingleAsync(ct);
    public Task<bool> OverlapsAtAsync(Guid room,DateOnly arrival,DateOnly departure,DateTimeOffset now,CancellationToken ct)=>db.Database.SqlQuery<bool>($"""
        SELECT (EXISTS(SELECT FROM reservations.room_allocations a JOIN reservations.reservations r ON r.id=a.reservation_id WHERE a.room_id={room} AND a.active AND a.period && daterange({arrival},{departure},'[)') AND (r.status<>'PENDIENTE' OR r.expires_at>{now}))
          OR ({arrival}=({now} AT TIME ZONE 'America/Lima')::date AND EXISTS(SELECT FROM reservations.stays WHERE room_id={room} AND checked_out_at IS NULL))) AS "Value"
        """).SingleAsync(ct);
    public async Task<ReservationView> InsertAsync(ReservationActor actor,CreateReservation input,AcceptedTerms terms,DateTimeOffset now,CancellationToken ct)
    {
        var id=Guid.NewGuid();var code="HV-"+id.ToString("N");var owner=input.Channel=="WEB"?(Guid?)actor.Id:null;var expires=now.AddMinutes(15);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
            VALUES({id},{code},{input.RoomId},{owner},{actor.Id},{input.Channel},'PENDIENTE',daterange({input.Arrival},{input.Departure},'[)'),{input.Guests},{terms.Total},'PEN',{terms.PolicyVersion},{terms.PolicyRevision},{now},{expires},1)
            """,ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) VALUES({id},{input.RoomId},daterange({input.Arrival},{input.Departure},'[)'),'PENDIENTE')",ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO reservations.guest_contacts(reservation_id,contact_name,guest_name,email,phone) VALUES({id},{input.ContactName},{input.GuestName},{input.Contact.Email},{input.Contact.Phone})",ct);
        foreach(var n in terms.Nights)
        {
            Guid? baseId=n.Kind=="BASE"?n.RateId:null;Guid? festiveId=n.Kind=="FESTIVE"?n.RateId:null;
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO reservations.price_nights(reservation_id,night_date,amount,kind,base_rate_id,festive_rate_id) VALUES({id},{n.Date},{n.Amount},{n.Kind},{baseId},{festiveId})",ct);
        }
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at,actor_id) VALUES({Guid.NewGuid()},{id},1,NULL,'PENDIENTE',{now},{actor.Id})",ct);
        var view=new ReservationView(id,code,input.RoomId,input.Arrival,input.Departure,input.Guests,input.Channel!,"PENDIENTE",terms.Total.ToString("F2",CultureInfo.InvariantCulture),"PEN",terms.PolicyVersion,expires,null,null,1);
        return view;
    }
}
