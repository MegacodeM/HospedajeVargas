using System.Security.Claims;
using Hv.Rooms.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
namespace Hv.Rooms.Presentation;
public static class CatalogEndpoints
{
    public static void MapRoomCatalog(this IEndpointRouteBuilder routes)
    {
        var root=routes.MapGroup("");
        root.AddEndpointFilter(async(c,next)=>{try{return await next(c);}catch(InventoryException e){return Results.StatusCode(e.Status);}});
        root.MapGet("/api/v1/public/rooms",async(HttpContext h,IPublicCatalogReader f)=>Results.Ok(await f.ListAsync(Filter(h),h.RequestAborted))).Produces<InventoryPage<PublicRoom>>();
        root.MapGet("/api/v1/public/rooms/{id:guid}",async(Guid id,HttpContext h,IPublicCatalogReader f)=>Results.Ok(await f.DetailAsync(id,h.RequestAborted))).Produces<PublicRoom>();
        root.MapGet("/media/rooms/{id:guid}.png",async(Guid id,HttpContext h,IRoomCatalogFacade f)=>
        {
            var photo=await f.OpenPhotoAsync(id,h.RequestAborted);if(photo==null)return Results.NotFound();
            h.Response.Headers.XContentTypeOptions="nosniff";h.Response.Headers.CacheControl="public,max-age=31536000,immutable";
            return Results.Stream(photo.Bytes,photo.ContentType);
        });
        var admin=root.MapGroup("/api/v1/admin/rooms").RequireAuthorization(p=>p.RequireRole("ADMIN"));
        admin.MapPut("/{id:guid}/publication",async(Guid id,PublicationEdit body,HttpContext h,IRoomCatalogFacade f)=>Results.Ok(await f.PublishAsync(Actor(h),id,body,h.RequestAborted))).Produces<RoomView>();
        admin.MapPut("/{id:guid}/photo",async(Guid id,HttpContext h,IRoomCatalogFacade f)=>
        {
            if(!h.Request.HasFormContentType || h.Request.ContentType?.StartsWith("multipart/form-data",StringComparison.OrdinalIgnoreCase)!=true)return Results.StatusCode(415);
            IFormCollection data;try{data=await h.Request.ReadFormAsync(h.RequestAborted);}catch(InvalidDataException){return Results.BadRequest();}
            if(data.Count!=1 || data["version"].Count!=1 || !long.TryParse(data["version"],out var version) || data.Files.Count!=1 || data.Files[0].Name!="file")return Results.BadRequest();
            using var stream=data.Files[0].OpenReadStream();return Results.Ok(await f.PhotoAsync(Actor(h),id,version,stream,h.RequestAborted));
        }).Produces<RoomView>();
    }
    private static InventoryActor Actor(HttpContext h)=>new(Guid.Parse(h.User.FindFirstValue(ClaimTypes.NameIdentifier)!),
        Guid.Parse(h.User.FindFirstValue("hv-session-id")!),(Guid)h.Items["CorrelationId"]!);
    private static CatalogFilter Filter(HttpContext h)
    {
        var q=h.Request.Query;
        if(q.Any(x=>x.Value.Count!=1 || x.Key is not ("page" or "pageSize" or "typeId" or "guests")))throw new InventoryException(400);
        if(!int.TryParse(q["page"].FirstOrDefault()??"1",out var page) || !int.TryParse(q["pageSize"].FirstOrDefault()??"20",out var size))throw new InventoryException(400);
        Guid? type=null;int? guests=null;
        if(q.TryGetValue("typeId",out var t))type=Guid.TryParse(t,out var id)?id:throw new InventoryException(400);
        if(q.TryGetValue("guests",out var g))guests=int.TryParse(g,out var count)?count:throw new InventoryException(400);
        return new(page,size,type,guests);
    }
}
