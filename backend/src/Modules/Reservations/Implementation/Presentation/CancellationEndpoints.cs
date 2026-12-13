using System.Security.Claims;
using Hv.Reservations.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
namespace Hv.Reservations.Presentation;

public static class CancellationEndpoints
{
    public static void MapCancellation(this IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/v1/reservations/{id:guid}/cancel",async(Guid id,CancelRequest input,HttpContext h,IReservationCancellation cancellation)=>
            await Execute(h,id,cancellation,"cancel",input.Confirmed,input.Reason,null))
            .RequireAuthorization(p=>p.RequireRole("ADMIN","RECEPTIONIST","CUSTOMER")).Produces<ReservationView>();
        routes.MapPost("/api/v1/operations/reservations/{id:guid}/no-show",async(Guid id,NoShowRequest input,HttpContext h,IReservationCancellation cancellation)=>
            await Execute(h,id,cancellation,"no-show",true,input.Reason,null))
            .RequireAuthorization(p=>p.RequireRole("ADMIN","RECEPTIONIST")).Produces<ReservationView>();
        routes.MapPost("/api/v1/admin/reservations/{id:guid}/critical-cancellation",async(Guid id,CriticalCancellationRequest input,HttpContext h,IReservationCancellation cancellation)=>
            await Execute(h,id,cancellation,"critical",true,input.Reason,input.IncidentId))
            .RequireAuthorization(p=>p.RequireRole("ADMIN")).Produces<ReservationView>();
    }
    private static async Task<IResult> Execute(HttpContext h,Guid id,IReservationCancellation cancellation,string operation,bool confirmed,string? reason,Guid? incidentId)
    {
        h.Response.Headers.CacheControl="no-store";
        if(!h.Request.Headers.TryGetValue("Idempotency-Key",out var header) || header.Count!=1 || !Guid.TryParseExact(header[0],"D",out var key) || key==Guid.Empty)
        {h.Items["ProblemCode"]="IDEMPOTENCY_KEY_REQUIRED";return Results.BadRequest();}
        var actor=new ReservationActor(Guid.Parse(h.User.FindFirstValue(ClaimTypes.NameIdentifier)!),Guid.Parse(h.User.FindFirstValue("hv-session-id")!),
            h.User.FindFirstValue(ClaimTypes.Role)!, (Guid)h.Items["CorrelationId"]!);
        var result=await cancellation.CancelAsync(actor,id,key,operation,confirmed,reason,incidentId,h.RequestAborted);
        if(result.Replay)h.Response.Headers["Idempotency-Replayed"]="true";
        if(result.Status==200 && result.Reservation is not null)return Results.Ok(result.Reservation);
        if(result.Code is not null)h.Items["ProblemCode"]=result.Code;if(result.Status==503)h.Response.Headers.RetryAfter="1";
        return Results.StatusCode(result.Status);
    }
}
