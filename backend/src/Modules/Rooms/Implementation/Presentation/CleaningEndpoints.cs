using System.Security.Claims;
using Hv.Rooms.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Hv.Rooms.Presentation;

public static class CleaningEndpoints
{
    public static void MapCleaning(this IEndpointRouteBuilder routes)
    {
        var operations=routes.MapGroup("/api/v1/operations/cleaning-tasks").RequireAuthorization(p=>p.RequireRole("ADMIN","RECEPTIONIST"));
        operations.AddEndpointFilter(async(c,next)=>{try{return await next(c);}catch(InventoryException e){return Results.StatusCode(e.Status);}});
        operations.MapGet("",async(HttpContext h,ICleaningService service)=>{h.Response.Headers.CacheControl="no-store";return Results.Ok(await service.ListAsync(Actor(h),Filter(h,false),false,h.RequestAborted));}).Produces<CleaningPage>();
        operations.MapPut("/{id:guid}/assignee",async(Guid id,AssignCleaning input,HttpContext h,ICleaningService service)=>Result(h,await service.AssignAsync(Actor(h),id,input,h.RequestAborted))).Produces<CleaningTaskView>();
        var own=routes.MapGroup("/api/v1/housekeeping/tasks").RequireAuthorization(p=>p.RequireRole("HOUSEKEEPING"));
        own.AddEndpointFilter(async(c,next)=>{try{return await next(c);}catch(InventoryException e){return Results.StatusCode(e.Status);}});
        own.MapGet("",async(HttpContext h,ICleaningService service)=>{h.Response.Headers.CacheControl="no-store";return Results.Ok(await service.ListAsync(Actor(h),Filter(h,true),true,h.RequestAborted));}).Produces<CleaningPage>();
        own.MapPost("/{id:guid}/start",async(Guid id,CleaningCommand input,HttpContext h,ICleaningService service)=>await Execute(h,id,service,false)).Produces<CleaningTaskView>();
        own.MapPost("/{id:guid}/complete",async(Guid id,CleaningCommand input,HttpContext h,ICleaningService service)=>await Execute(h,id,service,true)).Produces<CleaningTaskView>();
    }
    private static CleaningActor Actor(HttpContext h)=>new(Guid.Parse(h.User.FindFirstValue(ClaimTypes.NameIdentifier)!),Guid.Parse(h.User.FindFirstValue("hv-session-id")!),
        h.User.FindFirstValue(ClaimTypes.Role)!, (Guid)h.Items["CorrelationId"]!);
    private static async Task<IResult> Execute(HttpContext h,Guid id,ICleaningService service,bool complete)
    {
        if(!h.Request.Headers.TryGetValue("Idempotency-Key",out var value) || value.Count!=1 || !Guid.TryParseExact(value[0],"D",out var key) || key==Guid.Empty)
        {h.Items["ProblemCode"]="IDEMPOTENCY_KEY_REQUIRED";return Results.BadRequest();}
        return Result(h,await service.ExecuteAsync(Actor(h),id,key,complete,h.RequestAborted));
    }
    private static IResult Result(HttpContext h,CleaningResult result)
    {
        h.Response.Headers.CacheControl="no-store";
        if(result.Replay)h.Response.Headers["Idempotency-Replayed"]="true";
        if(result.Code is not null)h.Items["ProblemCode"]=result.Code;
        if(result.Status==503)h.Response.Headers.RetryAfter="1";
        return result.Status==200 && result.Task is not null ? Results.Ok(result.Task) : Results.StatusCode(result.Status);
    }
    private static CleaningFilter Filter(HttpContext h,bool own)
    {
        var q=h.Request.Query;
        if(q.Any(x=>x.Value.Count!=1 || (x.Key is not ("page" or "pageSize") && (own || x.Key is not ("status" or "roomId")))) ||
           !int.TryParse(q["page"].FirstOrDefault()??"1",out var page) || page<1 ||
           !int.TryParse(q["pageSize"].FirstOrDefault()??"20",out var size) || size is <1 or >50)throw new InventoryException(400);
        Guid? room=null;if(q.TryGetValue("roomId",out var value))room=Guid.TryParse(value,out var id) && id!=Guid.Empty?id:throw new InventoryException(400);
        return new(page,size,q["status"].FirstOrDefault(),room);
    }
}
