using Hv.Identity.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Hv.Identity.Presentation;

public static class HousekeepingCandidates
{
    public static void MapHousekeepingCandidates(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/v1/operations/housekeeping-candidates",async(HttpContext h,IIdentityFacade identity)=>
        {
            var q=h.Request.Query;
            if(q.Any(x=>x.Value.Count!=1 || x.Key is not ("page" or "pageSize")) ||
               !int.TryParse(q["page"].FirstOrDefault()??"1",out var page) || page<1 ||
               !int.TryParse(q["pageSize"].FirstOrDefault()??"20",out var size) || size is <1 or >50)return Results.BadRequest();
            h.Response.Headers.CacheControl="no-store";
            return Results.Ok(await identity.ListHousekeepingCandidatesAsync(page,size,h.RequestAborted));
        }).RequireAuthorization(p=>p.RequireRole("ADMIN","RECEPTIONIST")).Produces<HousekeepingCandidatePage>();
    }
}
