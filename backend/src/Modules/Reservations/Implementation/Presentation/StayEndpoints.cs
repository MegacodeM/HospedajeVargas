using System.Security.Claims;
using Hv.Reservations.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Hv.Reservations.Presentation;

public static class StayEndpoints
{
    private sealed record CheckOutResponse(ReservationView Reservation, Guid? CleaningTaskId);
    public static void MapStays(this IEndpointRouteBuilder routes)
    {
        var group=routes.MapGroup("/api/v1/operations/reservations").RequireAuthorization(p=>p.RequireRole("ADMIN","RECEPTIONIST"));
        group.MapPost("/{id:guid}/check-in",async(Guid id,CheckInRequest input,HttpContext h,IStayService service)=>
            await Execute(h,id,service,true,input.IdentityVerified)).Produces<ReservationView>();
        group.MapPost("/{id:guid}/check-out",async(Guid id,CheckOutRequest input,HttpContext h,IStayService service)=>
            await Execute(h,id,service,false,false)).Produces<CheckOutResponse>();
    }
    private static async Task<IResult> Execute(HttpContext h,Guid id,IStayService service,bool checkIn,bool identityVerified)
    {
        h.Response.Headers.CacheControl="no-store";
        if(!h.Request.Headers.TryGetValue("Idempotency-Key",out var header) || header.Count!=1 || !Guid.TryParseExact(header[0],"D",out var key) || key==Guid.Empty)
        {h.Items["ProblemCode"]="IDEMPOTENCY_KEY_REQUIRED";return Results.BadRequest();}
        var actor=new ReservationActor(Guid.Parse(h.User.FindFirstValue(ClaimTypes.NameIdentifier)!),Guid.Parse(h.User.FindFirstValue("hv-session-id")!),
            h.User.FindFirstValue(ClaimTypes.Role)!, (Guid)h.Items["CorrelationId"]!);
        var result=await service.ExecuteAsync(actor,id,key,checkIn,identityVerified,h.RequestAborted);
        if(result.Replay)h.Response.Headers["Idempotency-Replayed"]="true";
        if(result.Status==200 && result.Reservation is not null)
            return checkIn ? Results.Ok(result.Reservation) : Results.Ok(new {result.Reservation,result.CleaningTaskId});
        if(result.Code is not null)h.Items["ProblemCode"]=result.Code;
        if(result.Status==503)h.Response.Headers.RetryAfter="1";
        return Results.StatusCode(result.Status);
    }
}
