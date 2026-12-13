using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using Hv.Billing.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
namespace Hv.Billing.Presentation;
public static class PricingEndpoints
{
    private sealed record BaseRateResponse(Guid Id, Guid TypeId, string Amount, string Currency, DateTimeOffset EffectiveAt, long Version);
    private sealed record FestiveRateResponse(Guid Id, Guid TypeId, DateOnly StartDate, DateOnly EndDate, string Amount, string Currency, bool Active, long Version);
    private sealed record QuoteNightResponse(DateOnly Date, string Amount, string Kind, Guid RateId, long RateVersion);
    private sealed record QuoteResponse(Guid RoomId, DateOnly Arrival, DateOnly Departure, int Guests, string Currency,
        IReadOnlyList<QuoteNightResponse> Nights, string Total, string PolicyVersion, long PolicyTextRevision, string PolicyText, string QuoteToken);
    private static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow};
    public static void MapPricing(this IEndpointRouteBuilder routes)
    {
        var quotes=routes.MapGroup("/api/v1");
        quotes.AddEndpointFilter(async(c,next)=>{try{return await next(c);}catch(PricingFault e){return Results.StatusCode(e.Status);}});
        quotes.MapGet("/public/quote",async(HttpContext h,IQuoteFacade f)=>Results.Ok(View(await f.QuoteAsync(QuoteQuery(h),"PUBLIC",null,h.RequestAborted)))).Produces<QuoteResponse>();
        quotes.MapGet("/operations/quote",async(HttpContext h,IQuoteFacade f)=>Results.Ok(View(await f.QuoteAsync(QuoteQuery(h),"STAFF",Guid.Parse(h.User.FindFirstValue(ClaimTypes.NameIdentifier)!),h.RequestAborted))))
            .RequireAuthorization(p=>p.RequireRole("ADMIN","RECEPTIONIST")).Produces<QuoteResponse>();
        var g=routes.MapGroup("/api/v1/admin").RequireAuthorization(p=>p.RequireRole("ADMIN"));
        g.AddEndpointFilter(async (c,next)=>{try{return await next(c);}catch(PricingFault e){return Results.StatusCode(e.Status);}catch(JsonException){return Results.BadRequest();}});
        g.MapGet("/rates/base",async (HttpContext h,IPricingFacade f)=>{var p=await f.BaseRatesAsync(Filter(h,false),h.RequestAborted);return Results.Ok(new {items=p.Items.Select(View),p.Page,p.PageSize,p.Total});}).Produces<RatePage<BaseRateResponse>>();
        g.MapGet("/rates/festive",async (HttpContext h,IPricingFacade f)=>{var p=await f.FestiveRatesAsync(Filter(h,true),h.RequestAborted);return Results.Ok(new {items=p.Items.Select(View),p.Page,p.PageSize,p.Total});}).Produces<RatePage<FestiveRateResponse>>();
        g.MapPut("/room-types/{id:guid}/base-rate",async (Guid id,BaseEdit body,HttpContext h,IPricingFacade f)=>Results.Ok(View(await f.SetBaseAsync(Actor(h),id,body,h.RequestAborted)))).Produces<BaseRateResponse>();
        g.MapPost("/rates/festive",async (FestiveCreate body,HttpContext h,IPricingFacade f)=>Results.Json(View(await f.CreateFestiveAsync(Actor(h),body,h.RequestAborted)),statusCode:201)).Produces<FestiveRateResponse>(201);
        g.MapPatch("/rates/festive/{id:guid}",async (Guid id,JsonElement body,HttpContext h,IPricingFacade f)=>
        {
            if(body.ValueKind!=JsonValueKind.Object || body.EnumerateObject().Any(x=>x.Value.ValueKind==JsonValueKind.Null)) return Results.BadRequest();
            var edit=body.Deserialize<FestiveEdit>(Json); return edit==null ? Results.BadRequest() : Results.Ok(View(await f.EditFestiveAsync(Actor(h),id,edit,h.RequestAborted)));
        }).Accepts<FestiveEdit>("application/json").Produces<FestiveRateResponse>();
    }
    private static object View(BaseRate r)=>new {r.Id,r.TypeId,amount=r.Amount.ToString("F2",System.Globalization.CultureInfo.InvariantCulture),currency="PEN",r.EffectiveAt,r.Version};
    private static object View(FestiveRate r)=>new {r.Id,r.TypeId,r.StartDate,r.EndDate,amount=r.Amount.ToString("F2",System.Globalization.CultureInfo.InvariantCulture),currency="PEN",r.Active,r.Version};
    private static object View(Quotation q)=>new {q.Snapshot.RoomId,q.Snapshot.Arrival,q.Snapshot.Departure,q.Snapshot.Guests,currency="PEN",
        nights=q.Snapshot.Nights.Select(n=>new {n.Date,amount=n.Amount.ToString("F2",System.Globalization.CultureInfo.InvariantCulture),n.Kind,n.RateId,n.RateVersion}),
        total=q.Snapshot.Total.ToString("F2",System.Globalization.CultureInfo.InvariantCulture),q.Snapshot.PolicyVersion,q.Snapshot.PolicyTextRevision,q.Snapshot.PolicyText,quoteToken=q.Token};
    private static QuoteRequest QuoteQuery(HttpContext h)
    {
        h.Response.Headers.CacheControl="no-store"; var q=h.Request.Query;
        if(q.Count!=4 || q.Any(p=>p.Value.Count!=1 || p.Key is not ("roomId" or "arrival" or "departure" or "guests")) ||
            !Guid.TryParse(q["roomId"],out var id) || !DateOnly.TryParseExact(q["arrival"],"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var arrival) ||
            !DateOnly.TryParseExact(q["departure"],"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var departure) || !int.TryParse(q["guests"],out var guests)) throw new PricingFault(400);
        return new(id,arrival,departure,guests);
    }
    private static PricingActor Actor(HttpContext h)=>new(Guid.Parse(h.User.FindFirstValue(ClaimTypes.NameIdentifier)!),Guid.Parse(h.User.FindFirstValue("hv-session-id")!),(Guid)h.Items["CorrelationId"]!);
    private static RateFilter Filter(HttpContext h,bool festive)
    {
        var q=h.Request.Query;
        if(q.Any(x=>x.Value.Count!=1 || (x.Key is not ("page" or "pageSize" or "typeId") && !(festive && x.Key=="active")))) throw new PricingFault(400);
        if(!int.TryParse(q["page"].FirstOrDefault()??"1",out var page) || !int.TryParse(q["pageSize"].FirstOrDefault()??"20",out var size)) throw new PricingFault(400);
        Guid? type=null; bool? active=null;
        if(q.TryGetValue("typeId",out var t)) type=Guid.TryParse(t,out var id)?id:throw new PricingFault(400);
        if(q.TryGetValue("active",out var a)) active=bool.TryParse(a,out var b)?b:throw new PricingFault(400);
        return new(page,size,type,active);
    }
}
