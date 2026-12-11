using System.Data;
using System.Globalization;
using Hv.Billing.Contracts;
using Hv.Reservations.Application;
using Hv.Reservations.Contracts;
using Hv.Rooms.Contracts;
using Microsoft.EntityFrameworkCore;
using Npgsql;
namespace HospedajeVargas.Api.Orchestration;
public sealed class AvailabilityDependencies(NpgsqlConnection connection,DbContext[] contexts,IRoomsFacade rooms,IPricingFacade pricing,IQuoteFacade quotes,
    IOperationalEligibility operational,IReservationCreateStore reservations,IExpiryStore clock) : IAvailabilityDependencies
{
    public async Task<AvailabilityPage> SearchSnapshotAsync(AvailabilityRequest request,ReservationActor? actor,CancellationToken ct)
    {
        if(connection.State!=ConnectionState.Open)await connection.OpenAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead,ct);
        try
        {
            foreach(var context in contexts)await context.Database.UseTransactionAsync(tx,ct);
            var now=await clock.EffectiveNowAsync(ct);var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now,TimeZoneInfo.FindSystemTimeZoneById("America/Lima")).DateTime);
            if(request.Arrival<today || request.Arrival>today.AddDays(365))throw new ReservationFault(400);
            var allRooms=new List<RoomView>();var allTypes=new Dictionary<Guid,RoomTypeView>();
            for(var page=1;;page++) {var result=await rooms.RoomsAsync(new(page,50,null,null),ct);allRooms.AddRange(result.Items);if((long)page*50>=result.Total)break;}
            for(var page=1;;page++) {var result=await rooms.TypesAsync(new(page,50,null,null),ct);foreach(var type in result.Items)allTypes[type.Id]=type;if((long)page*50>=result.Total)break;}
            var items=new List<AvailabilityItem>();
            foreach(var room in allRooms.OrderBy(x=>x.Id))
            {
                if(!allTypes.TryGetValue(room.TypeId,out var type) || !type.Active ||
                    !AvailabilityRules.Eligible(new(room.Id,room.Active,room.Published,Math.Min(room.Capacity,type.Capacity),room.Occupancy,room.Cleaning),request.Arrival,today,request.Guests,actor!=null))continue;
                if(await reservations.OverlapsAtAsync(room.Id,request.Arrival,request.Departure,now,ct))continue;
                var allowed=await operational.AllowsAsync(room.Id,request.Arrival,request.Departure,now,ct);
                if(allowed is null)throw new ReservationFault(503);if(!allowed.Value)continue;
                Quotation q;
                try {q=await quotes.QuoteAsync(new(room.Id,request.Arrival,request.Departure,request.Guests),actor==null?"PUBLIC":"STAFF",actor?.Id,ct);}
                catch(PricingFault e){throw new ReservationFault(e.Status);}
                var reference=await pricing.BaseRatesAsync(new(1,1,room.TypeId,null),ct);var amount=reference.Items.SingleOrDefault()?.Amount ?? throw new ReservationFault(503);
                AvailabilityRoom view;
                if(actor is null)
                {
                    if(room.Photo is not RoomPhoto photo)continue;
                    view=new(room.Id,room.Capacity,new(photo.Id,photo.Url),TypeName:type.Name,Description:type.Description,IndicativeNightPrice:amount.ToString("F2",CultureInfo.InvariantCulture),Currency:"PEN");
                }
                else
                {
                    var photo=room.Photo as RoomPhoto;
                    view=new(room.Id,room.Capacity,photo is null?null:new(photo.Id,photo.Url),Number:room.Number,TypeId:room.TypeId,Active:room.Active,Published:room.Published,Occupancy:room.Occupancy,Cleaning:room.Cleaning,Operability:room.Operability,Version:room.Version);
                }
                var s=q.Snapshot;
                var quote=new AvailabilityQuote(s.RoomId,s.Arrival,s.Departure,s.Guests,"PEN",s.Nights.Select(n=>new AvailabilityNight(n.Date,n.Amount.ToString("F2",CultureInfo.InvariantCulture),n.Kind,n.RateId,n.RateVersion)).ToArray(),
                    s.Total.ToString("F2",CultureInfo.InvariantCulture),s.PolicyVersion,s.PolicyTextRevision,s.PolicyText,q.Token);
                items.Add(new(view,quote));
            }
            var skip=((long)request.Page-1)*request.PageSize;var selected=skip>=items.Count?[]:items.Skip((int)skip).Take(request.PageSize).ToList();
            await tx.CommitAsync(ct);return new(selected,request.Page,request.PageSize,items.Count);
        }
        catch {await tx.RollbackAsync(CancellationToken.None);throw;}
        finally {foreach(var context in contexts)await context.Database.UseTransactionAsync(null,CancellationToken.None);}
    }
}
