using System.Security.Claims;
using Hv.Billing.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Hv.Billing.Presentation;

public static class PaymentEndpoints
{
    public static void MapPayments(this IEndpointRouteBuilder routes)
    {
        var group=routes.MapGroup("/api/v1/reservations/{id:guid}/payments")
            .RequireAuthorization(p=>p.RequireRole("ADMIN","RECEPTIONIST","CUSTOMER"));
        group.MapPost("",async(Guid id,SimulatePayment input,HttpContext h,IPayments payments)=>
        {
            h.Response.Headers.CacheControl="no-store";
            if(!h.Request.Headers.TryGetValue("Idempotency-Key",out var header) || header.Count!=1 ||
                !Guid.TryParseExact(header[0],"D",out var key) || key==Guid.Empty)
            {h.Items["ProblemCode"]="IDEMPOTENCY_KEY_REQUIRED";return Results.BadRequest();}
            var result=await payments.PayAsync(Actor(h),id,key,input,h.RequestAborted);
            if(result.Replay)h.Response.Headers["Idempotency-Replayed"]="true";
            if(result.Status==201 && result.Result is not null)
            {
                h.Response.Headers.Location=$"/api/v1/reservations/{id:D}/payments/{result.Result.Payment.Id:D}";
                return Results.Json(result.Result,statusCode:201);
            }
            if(result.Code is not null)h.Items["ProblemCode"]=result.Code;
            if(result.Status==503)h.Response.Headers.RetryAfter="1";
            return Results.StatusCode(result.Status);
        }).Produces<PaymentResult>(201);
        group.MapGet("",async(Guid id,HttpContext h,IPayments payments)=>
        {
            h.Response.Headers.CacheControl="no-store";var q=h.Request.Query;
            if(q.Any(x=>x.Value.Count!=1 || x.Key is not ("page" or "pageSize")) ||
                !int.TryParse(q["page"].FirstOrDefault()??"1",out var page) || page<1 ||
                !int.TryParse(q["pageSize"].FirstOrDefault()??"20",out var size) || size is <1 or >50) return Results.BadRequest();
            var result=await payments.ListAsync(Actor(h),id,page,size,h.RequestAborted);
            return result is null ? Results.NotFound() : Results.Ok(result);
        }).Produces<PaymentPage>();
        group.MapGet("/{paymentId:guid}",async(Guid id,Guid paymentId,HttpContext h,IPayments payments)=>
        {
            h.Response.Headers.CacheControl="no-store";
            var result=await payments.GetAsync(Actor(h),id,paymentId,h.RequestAborted);
            return result is null ? Results.NotFound() : Results.Ok(result);
        }).Produces<PaymentView>();
    }
    private static PaymentActor Actor(HttpContext h)=>new(Guid.Parse(h.User.FindFirstValue(ClaimTypes.NameIdentifier)!),
        Guid.Parse(h.User.FindFirstValue("hv-session-id")!),h.User.FindFirstValue(ClaimTypes.Role)!, (Guid)h.Items["CorrelationId"]!);
}
