using System.Security.Claims;
using Hv.Notifications.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Hv.Notifications.Presentation;

public static class NotificationsEndpoints
{
    public static void MapNotifications(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1/me/notifications").RequireAuthorization();
        group.MapGet("", async (HttpContext h, INotificationsFacade service) =>
        {
            var q = h.Request.Query;
            if (q.Any(x => x.Value.Count != 1 || x.Key is not ("page" or "pageSize" or "unread")) ||
                !int.TryParse(q["page"].FirstOrDefault() ?? "1", out var page) || page < 1 ||
                !int.TryParse(q["pageSize"].FirstOrDefault() ?? "20", out var size) || size is < 1 or > 50) return Results.BadRequest();
            bool? unread = null;
            if (q.TryGetValue("unread", out var value)) { if (!bool.TryParse(value, out var parsed)) return Results.BadRequest(); unread = parsed; }
            h.Response.Headers.CacheControl = "no-store";
            return Results.Ok(await service.ListOwnAsync(UserId(h), page, size, unread, h.RequestAborted));
        }).Produces<NotificationPage>();
        group.MapPut("/{id:guid}/read", async (Guid id, HttpContext h, INotificationsFacade service) =>
        {
            h.Response.Headers.CacheControl = "no-store";
            var result = await service.MarkOwnReadAsync(UserId(h), id, h.RequestAborted);
            return result is null ? Results.NotFound() : Results.Ok(result);
        }).Produces<NotificationView>();
    }
    private static Guid UserId(HttpContext h) => Guid.Parse(h.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
