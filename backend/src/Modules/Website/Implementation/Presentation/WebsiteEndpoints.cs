using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using Hv.Website.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
namespace Hv.Website.Presentation;

public static class WebsiteEndpoints
{
    private sealed record PublicWebsiteResponse(SiteView Site, IReadOnlyList<ServiceView> Services, ContactView Contact, PolicyView? Policy, JsonElement[] Gallery, string CatalogPath);
    private sealed record AdminWebsiteResponse(SiteView Site, IReadOnlyList<ServiceView> Services, ContactView Contact, PolicyView? Policy, JsonElement[] Gallery);
    private static readonly JsonSerializerOptions PatchJson = new(JsonSerializerDefaults.Web) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };
    public static void MapWebsite(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("");
        group.AddEndpointFilter(async (context, next) =>
        {
            try { return await next(context); }
            catch (ContentFault e) { return Results.StatusCode(e.Status); }
            catch (JsonException) { return Results.BadRequest(); }
        });
        group.MapGet("/api/v1/public/website", async (IPublicWebsiteReader reader, CancellationToken ct) =>
        {
            var v = await reader.ReadAsync(ct);
            return Results.Ok(new { v.Site, v.Services, v.Contact, v.Policy, gallery = Array.Empty<object>(), catalogPath = "/api/v1/public/rooms" });
        }).Produces<PublicWebsiteResponse>();
        group.MapGet("/media/website/{id:guid}.png", async (Guid id, IWebsiteFacade f, HttpContext h) =>
        {
            var media = await f.OpenCoverAsync(id, h.RequestAborted);
            if (media is null) return Results.NotFound();
            h.Response.Headers.XContentTypeOptions = "nosniff";
            h.Response.Headers.CacheControl = "public,max-age=31536000,immutable";
            return Results.Stream(media.Bytes, media.ContentType);
        });
        var admin = group.MapGroup("/api/v1/admin/website").RequireAuthorization(p => p.RequireRole("ADMIN"));
        admin.MapGet("", async (IWebsiteFacade f, CancellationToken ct) =>
        {
            var v = await f.ReadAsync(false, ct);
            return Results.Ok(new { v.Site, v.Services, v.Contact, v.Policy, gallery = Array.Empty<object>() });
        }).Produces<AdminWebsiteResponse>();
        admin.MapPut("/general", async (SiteEdit e, IWebsiteFacade f, HttpContext h) => Results.Ok(await f.GeneralAsync(Actor(h), e, h.RequestAborted))).Produces<SiteView>();
        admin.MapPost("/services", async (ServiceCreate e, IWebsiteFacade f, HttpContext h) => Results.Json(await f.CreateAsync(Actor(h), e, h.RequestAborted), statusCode: 201)).Produces<ServiceView>(201);
        admin.MapPatch("/services/{id:guid}", async (Guid id, JsonElement body, IWebsiteFacade f, HttpContext h) =>
        {
            if (body.ValueKind != JsonValueKind.Object || body.EnumerateObject().Any(x => x.Value.ValueKind == JsonValueKind.Null)) return Results.BadRequest();
            var edit = body.Deserialize<ServiceEdit>(PatchJson);
            return edit == null ? Results.BadRequest() : Results.Ok(await f.ServiceAsync(Actor(h), id, edit, h.RequestAborted));
        }).Accepts<ServiceEdit>("application/json").Produces<ServiceView>();
        admin.MapPut("/contact", async (ContactEdit e, IWebsiteFacade f, HttpContext h) => Results.Ok(await f.ContactAsync(Actor(h), e, h.RequestAborted))).Produces<ContactView>();
        admin.MapPut("/policy-text", async (PolicyEdit e, IWebsiteFacade f, HttpContext h) => Results.Ok(await f.PolicyAsync(Actor(h), e, h.RequestAborted))).Produces<PolicyView>();
        admin.MapPut("/cover", async (HttpContext h, IWebsiteFacade f) =>
        {
            if (!h.Request.HasFormContentType || h.Request.ContentType?.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase) != true) return Results.StatusCode(415);
            IFormCollection data;
            try { data = await h.Request.ReadFormAsync(h.RequestAborted); }
            catch (InvalidDataException) { return Results.BadRequest(); }
            if (data.Count != 1 || data["version"].Count != 1 || !long.TryParse(data["version"], out var version) ||
                data.Files.Count != 1 || data.Files[0].Name != "file") return Results.BadRequest();
            using var stream = data.Files[0].OpenReadStream();
            return Results.Ok(await f.CoverAsync(Actor(h), version, stream, h.RequestAborted));
        }).Produces<SiteView>();
    }
    private static Editor Actor(HttpContext h) => new(Guid.Parse(h.User.FindFirstValue(ClaimTypes.NameIdentifier)!), (Guid)h.Items["CorrelationId"]!);
}
