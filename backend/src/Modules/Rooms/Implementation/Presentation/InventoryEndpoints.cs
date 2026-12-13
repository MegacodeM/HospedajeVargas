using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using Hv.Rooms.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Hv.Rooms.Presentation;

public static class InventoryEndpoints
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        NumberHandling = JsonNumberHandling.Strict
    };
    public static void MapInventory(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1/admin").RequireAuthorization(policy => policy.RequireRole("ADMIN"));
        group.AddEndpointFilter(async (ctx,next) =>
        {
            try { return await next(ctx); }
            catch (InventoryException ex) { return Results.StatusCode(ex.Status); }
            catch (JsonException) { return Results.BadRequest(); }
        });
        group.MapGet("/room-types", async (HttpContext h, IRoomsFacade f) =>
            Results.Ok(await f.TypesAsync(Filter(h,false),h.RequestAborted))).Produces<InventoryPage<RoomTypeView>>();
        group.MapGet("/rooms", async (HttpContext h, IRoomsFacade f) =>
            Results.Ok(await f.RoomsAsync(Filter(h,true),h.RequestAborted))).Produces<InventoryPage<RoomView>>();
        group.MapPost("/room-types", async (CreateRoomType body, HttpContext h, IRoomsFacade f) =>
            Results.Json(await f.CreateAsync(Actor(h),body,h.RequestAborted),statusCode:201)).Produces<RoomTypeView>(201);
        group.MapPost("/rooms", async (CreateRoom body, HttpContext h, IRoomsFacade f) =>
            Results.Json(await f.CreateAsync(Actor(h),body,h.RequestAborted),statusCode:201)).Produces<RoomView>(201);
        group.MapPatch("/room-types/{id:guid}", async (Guid id, JsonElement body, HttpContext h, IRoomsFacade f) =>
            Results.Ok(await f.UpdateAsync(Actor(h),Id(id),Patch<UpdateRoomType>(body),h.RequestAborted))).Accepts<UpdateRoomType>("application/json").Produces<RoomTypeView>();
        group.MapPatch("/rooms/{id:guid}", async (Guid id, JsonElement body, HttpContext h, IRoomsFacade f) =>
            Results.Ok(await f.UpdateAsync(Actor(h),Id(id),Patch<UpdateRoom>(body),h.RequestAborted))).Accepts<UpdateRoom>("application/json").Produces<RoomView>();
    }
    private static T Patch<T>(JsonElement json)
    {
        if (json.ValueKind != JsonValueKind.Object) throw new InventoryException(400);
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in json.EnumerateObject())
            if (!keys.Add(field.Name) || field.Value.ValueKind == JsonValueKind.Null) throw new InventoryException(400);
        if (keys.Count < 2 || !keys.Contains("version")) throw new InventoryException(400);
        return json.Deserialize<T>(Json) ?? throw new InventoryException(400);
    }
    private static Guid Id(Guid id) => id == Guid.Empty ? throw new InventoryException(400) : id;
    private static InventoryActor Actor(HttpContext h) => new(Guid.Parse(h.User.FindFirstValue(ClaimTypes.NameIdentifier)!),
        Guid.Parse(h.User.FindFirstValue("hv-session-id")!), (Guid)h.Items["CorrelationId"]!);
    private static InventoryFilter Filter(HttpContext h,bool rooms)
    {
        var query = h.Request.Query;
        if (query.Any(p=>p.Value.Count != 1 || (p.Key is not ("page" or "pageSize" or "active") && !(rooms && p.Key=="typeId")))) throw new InventoryException(400);
        if (!int.TryParse(query["page"].FirstOrDefault() ?? "1",out var page) || page < 1 ||
            !int.TryParse(query["pageSize"].FirstOrDefault() ?? "20",out var size) || size is <1 or >50) throw new InventoryException(400);
        bool? active = null;
        Guid? type = null;
        if (query.TryGetValue("active", out var a)) active = bool.TryParse(a,out var b) ? b : throw new InventoryException(400);
        if (query.TryGetValue("typeId", out var t)) type = Guid.TryParse(t,out var id) ? Id(id) : throw new InventoryException(400);
        return new(page,size,active,type);
    }
}
