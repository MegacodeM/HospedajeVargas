using System.Globalization;
using System.Security.Claims;
using Hv.Reservations.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
namespace Hv.Reservations.Presentation;
public static class ReservationEndpoints
{
    private sealed record DetailResponse(Guid Id,string Code,Guid RoomId,DateOnly Arrival,DateOnly Departure,int Guests,string Channel,string Status,
        string Total,string Currency,string PolicyVersion,DateTimeOffset ExpiresAt,DateTimeOffset? CheckedInAt,DateTimeOffset? CheckedOutAt,long Version,IReadOnlyList<ReservationNight> PriceBreakdown);
    public static void MapReservations(this IEndpointRouteBuilder routes)
    {
        var publicAvailability=routes.MapGroup("/api/v1/public");
        publicAvailability.AddEndpointFilter(async(c,next)=>{try{return await next(c);}catch(ReservationFault e){return Results.StatusCode(e.Status);}});
        publicAvailability.MapGet("/availability",async(HttpContext h,IReservationAvailability availability)=>
        {h.Response.Headers.CacheControl="no-store";return Results.Ok(await availability.SearchAsync(AvailabilityFilter(h),null,h.RequestAborted));}).Produces<AvailabilityPage>();
        var operations=routes.MapGroup("/api/v1/operations").RequireAuthorization(p=>p.RequireRole("ADMIN","RECEPTIONIST"));
        operations.AddEndpointFilter(async(c,next)=>{try{return await next(c);}catch(ReservationFault e){return Results.StatusCode(e.Status);}});
        operations.MapGet("/availability",async(HttpContext h,IReservationAvailability availability)=>
        {h.Response.Headers.CacheControl="no-store";return Results.Ok(await availability.SearchAsync(AvailabilityFilter(h),Actor(h),h.RequestAborted));}).Produces<AvailabilityPage>();
        var group=routes.MapGroup("/api/v1/reservations").RequireAuthorization(p=>p.RequireRole("ADMIN","RECEPTIONIST","CUSTOMER"));
        group.AddEndpointFilter(async(c,next)=>{try{return await next(c);}catch(ReservationFault e){return Results.StatusCode(e.Status);}});
        group.MapGet("",async(HttpContext h,IReservationsReader reader)=>
        {
            h.Response.Headers.CacheControl="no-store";return Results.Ok(await reader.ListAsync(Actor(h),Filter(h),h.RequestAborted));
        }).Produces<ReservationPage>();
        group.MapGet("/{id:guid}",async(Guid id,HttpContext h,IReservationsReader reader)=>
        {
            h.Response.Headers.CacheControl="no-store";var detail=await reader.DetailAsync(Actor(h),id,h.RequestAborted);var r=detail.Reservation;
            return Results.Ok(new {r.Id,r.Code,r.RoomId,r.Arrival,r.Departure,r.Guests,r.Channel,r.Status,r.Total,r.Currency,r.PolicyVersion,r.ExpiresAt,r.CheckedInAt,r.CheckedOutAt,r.Version,detail.PriceBreakdown});
        }).Produces<DetailResponse>();
        group.MapPost("",async(CreateReservation input,HttpContext h,IReservationsWriter writer)=>await Create(h,input,writer,false)).RequireAuthorization(p=>p.RequireRole("CUSTOMER")).Produces<ReservationView>(201);
        var staff=routes.MapGroup("/api/v1/operations/reservations").RequireAuthorization(p=>p.RequireRole("ADMIN","RECEPTIONIST"));
        staff.AddEndpointFilter(async(c,next)=>{try{return await next(c);}catch(ReservationFault e){return Results.StatusCode(e.Status);}});
        staff.MapPost("",async(CreateReservation input,HttpContext h,IReservationsWriter writer)=>await Create(h,input,writer,true)).Produces<ReservationView>(201);
    }
    private static ReservationActor Actor(HttpContext h)=>new(Guid.Parse(h.User.FindFirstValue(ClaimTypes.NameIdentifier)!),
        Guid.Parse(h.User.FindFirstValue("hv-session-id")!),h.User.FindFirstValue(ClaimTypes.Role)!, (Guid)h.Items["CorrelationId"]!);
    private static async Task<IResult> Create(HttpContext h,CreateReservation input,IReservationsWriter writer,bool staff)
    {
        h.Response.Headers.CacheControl="no-store";
        if(!h.Request.Headers.TryGetValue("Idempotency-Key",out var header) || header.Count!=1 || !Guid.TryParseExact(header[0],"D",out var key) || key==Guid.Empty)
        {h.Items["ProblemCode"]="IDEMPOTENCY_KEY_REQUIRED";return Results.BadRequest();}
        var result=await writer.CreateAsync(Actor(h),key,input,staff,h.RequestAborted);
        if(result.Status==201 && result.Reservation!=null)
        {
            h.Response.Headers.Location=$"/api/v1/reservations/{result.Reservation.Id:D}";
            if(result.Replay)h.Response.Headers["Idempotency-Replayed"]="true";
            return Results.Json(result.Reservation,statusCode:201);
        }
        if(result.Status==409 && result.NewQuote!=null)
        {
            var correlation=(Guid)h.Items["CorrelationId"]!;
            return Results.Problem(type:"urn:hv:problem:quote-changed",statusCode:409,title:"La cotización ha cambiado",
                detail:"Revisa y acepta la nueva cotización.",instance:$"urn:hv:request:{correlation:D}",
                extensions:new Dictionary<string,object?>{{"code","QUOTE_CHANGED"},{"traceId",System.Diagnostics.Activity.Current?.TraceId.ToString()??h.TraceIdentifier},{"correlationId",correlation.ToString("D")},{"newQuote",result.NewQuote}});
        }
        if(result.Status==503)h.Response.Headers.RetryAfter="1";
        if(result.ProblemCode is not null)h.Items["ProblemCode"]=result.ProblemCode;
        return Results.StatusCode(result.Status);
    }
    private static ReservationFilter Filter(HttpContext h)
    {
        var q=h.Request.Query;if(q.Any(p=>p.Value.Count!=1 || p.Key is not ("page" or "pageSize" or "status" or "from" or "to" or "code")))throw new ReservationFault(400);
        if(!int.TryParse(q["page"].FirstOrDefault()??"1",out var page) || !int.TryParse(q["pageSize"].FirstOrDefault()??"20",out var size))throw new ReservationFault(400);
        DateOnly? from=null,to=null;
        if(q.TryGetValue("from",out var f))from=DateOnly.TryParseExact(f,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var date)?date:throw new ReservationFault(400);
        if(q.TryGetValue("to",out var t))to=DateOnly.TryParseExact(t,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var date)?date:throw new ReservationFault(400);
        return new(page,size,q["status"].FirstOrDefault(),from,to,q["code"].FirstOrDefault());
    }
    private static AvailabilityRequest AvailabilityFilter(HttpContext h)
    {
        var q=h.Request.Query;
        if(q.Any(p=>p.Value.Count!=1 || p.Key is not ("arrival" or "departure" or "guests" or "page" or "pageSize")) ||
            !DateOnly.TryParseExact(q["arrival"],"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var arrival) ||
            !DateOnly.TryParseExact(q["departure"],"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var departure) ||
            !int.TryParse(q["guests"],out var guests) || !int.TryParse(q["page"].FirstOrDefault()??"1",out var page) || !int.TryParse(q["pageSize"].FirstOrDefault()??"20",out var size))throw new ReservationFault(400);
        return new(arrival,departure,guests,page,size);
    }
}
