using System.Security.Claims;
using Hv.Rooms.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Hv.Rooms.Presentation;

public static class OperationalEndpoints
{
    public static void MapOperations(this IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/v1/operations/rooms/{id:guid}/incidents",async(Guid id,CreateIncident input,HttpContext h,IOperationalService service)=>
            await Execute(h,key=>service.CreateIncidentAsync(Actor(h),id,key,input,h.RequestAborted)))
            .RequireAuthorization(p=>p.RequireRole("ADMIN","RECEPTIONIST","HOUSEKEEPING")).Produces<IncidentView>(201);
        routes.MapGet("/api/v1/operations/incidents",async(HttpContext h,IOperationalService service)=>
        {
            var f=Filter(h,true);h.Response.Headers.CacheControl="no-store";
            return f is null?Results.BadRequest():Results.Ok(await service.IncidentsAsync(f.Value.Page,f.Value.Size,f.Value.Status,f.Value.Room,h.RequestAborted));
        }).RequireAuthorization(p=>p.RequireRole("ADMIN","RECEPTIONIST")).Produces<OperationalPage<IncidentView>>();
        routes.MapGet("/api/v1/admin/rooms/{id:guid}/blocks",async(Guid id,HttpContext h,IOperationalService service,IStayRoomOperations rooms)=>
        {
            var f=Filter(h,false);h.Response.Headers.CacheControl="no-store";
            if(id==Guid.Empty || f is null)return Results.BadRequest();
            if(await rooms.GetAsync(id,h.RequestAborted) is null)return Results.NotFound();
            return Results.Ok(await service.BlocksAsync(id,f.Value.Page,f.Value.Size,h.RequestAborted));
        }).RequireAuthorization(p=>p.RequireRole("ADMIN")).Produces<OperationalPage<BlockView>>();
        routes.MapPost("/api/v1/admin/rooms/{id:guid}/maintenance",async(Guid id,PlanMaintenance input,HttpContext h,IOperationalService service)=>
            await Execute(h,key=>service.PlanAsync(Actor(h),id,key,input,h.RequestAborted))).RequireAuthorization(p=>p.RequireRole("ADMIN")).Produces<BlockView>(201);
        routes.MapPost("/api/v1/admin/incidents/{id:guid}/resolve",async(Guid id,ResolveOperational input,HttpContext h,IOperationalService service)=>
            await Execute(h,key=>service.ResolveAsync(Actor(h),id,key,true,input,h.RequestAborted))).RequireAuthorization(p=>p.RequireRole("ADMIN")).Produces<IncidentView>();
        routes.MapPost("/api/v1/admin/maintenance/{id:guid}/close",async(Guid id,ResolveOperational input,HttpContext h,IOperationalService service)=>
            await Execute(h,key=>service.ResolveAsync(Actor(h),id,key,false,input,h.RequestAborted))).RequireAuthorization(p=>p.RequireRole("ADMIN")).Produces<BlockView>();
    }
    private static OperationalActor Actor(HttpContext h)=>new(Guid.Parse(h.User.FindFirstValue(ClaimTypes.NameIdentifier)!),Guid.Parse(h.User.FindFirstValue("hv-session-id")!),
        h.User.FindFirstValue(ClaimTypes.Role)!, (Guid)h.Items["CorrelationId"]!);
    private static async Task<IResult> Execute(HttpContext h,Func<Guid,Task<OperationalResult>> work)
    {
        h.Response.Headers.CacheControl="no-store";
        if(!h.Request.Headers.TryGetValue("Idempotency-Key",out var value) || value.Count!=1 || !Guid.TryParseExact(value[0],"D",out var key) || key==Guid.Empty)
        {h.Items["ProblemCode"]="IDEMPOTENCY_KEY_REQUIRED";return Results.BadRequest();}
        var result=await work(key);
        if(result.Replay)h.Response.Headers["Idempotency-Replayed"]="true";
        if(result.Code is not null)h.Items["ProblemCode"]=result.Code;
        if(result.Status==503)h.Response.Headers.RetryAfter="1";
        if(result.Status is 200 or 201)
        {
            object body=(object?)result.Incident??result.Block!;
            return Results.Json(body,statusCode:result.Status);
        }
        return Results.StatusCode(result.Status);
    }
    private static (int Page,int Size,string? Status,Guid? Room)? Filter(HttpContext h,bool incidents)
    {
        var q=h.Request.Query;
        if(q.Any(x=>x.Value.Count!=1 || (x.Key is not ("page" or "pageSize") && (!incidents || x.Key is not ("status" or "roomId")))) ||
           !int.TryParse(q["page"].FirstOrDefault()??"1",out var page) || page<1 || !int.TryParse(q["pageSize"].FirstOrDefault()??"20",out var size) || size is <1 or >50)return null;
        var status=q["status"].FirstOrDefault();if(status is not null && status is not ("ABIERTA" or "RESUELTA"))return null;
        Guid? room=null;if(q.TryGetValue("roomId",out var value)){if(!Guid.TryParse(value,out var id) || id==Guid.Empty)return null;room=id;}
        return (page,size,status,room);
    }
}
