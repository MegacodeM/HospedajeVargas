using System.Globalization;
using Hv.Reporting.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Hv.Reporting.Presentation;
public static class ReportingEndpoints
{
    public static void MapReporting(this IEndpointRouteBuilder routes)
    {
        var group=routes.MapGroup("/api/v1/admin").RequireAuthorization(p=>p.RequireRole("ADMIN"));
        group.MapGet("/reports/occupancy",async (HttpContext h,IReportingFacade f)=>
        { if(!Range(h,["from","to"],out var from,out var to))return Results.BadRequest();h.Response.Headers.CacheControl="no-store";var value=await f.OccupancyAsync(from,to,h.RequestAborted);return value is null?Results.BadRequest():Results.Ok(value); }).Produces<OccupancyReport>();
        group.MapGet("/reports/revenue",async (HttpContext h,IReportingFacade f)=>
        { if(!Range(h,["from","to"],out var from,out var to))return Results.BadRequest();h.Response.Headers.CacheControl="no-store";return Results.Ok(await f.RevenueAsync(from,to,h.RequestAborted)); }).Produces<RevenueReport>();
        group.MapGet("/reports/reservations",async (HttpContext h,IReportingFacade f)=>
        {
            if(!Range(h,["from","to","status","channel"],out var from,out var to))return Results.BadRequest();
            var status=h.Request.Query["status"].FirstOrDefault();var channel=h.Request.Query["channel"].FirstOrDefault();
            if(status is not null and not ("PENDIENTE" or "CONFIRMADA" or "EXPIRADA" or "CANCELADA" or "CHECK_IN" or "FINALIZADA") || channel is not null and not ("WEB" or "PRESENCIAL" or "TELEFONICO"))return Results.BadRequest();
            h.Response.Headers.CacheControl="no-store";return Results.Ok(await f.ReservationsAsync(from,to,status,channel,h.RequestAborted));
        }).Produces<ReservationsReport>();
        group.MapGet("/audit",async (HttpContext h,IReportingFacade f)=>
        {
            var q=h.Request.Query;
            if(q.Any(x=>x.Value.Count!=1 || x.Key is not ("page" or "pageSize" or "from" or "to" or "action" or "result")) ||
                !int.TryParse(q["page"].FirstOrDefault()??"1",out var page) || page<1 || !int.TryParse(q["pageSize"].FirstOrDefault()??"20",out var size) || size is <1 or >50)return Results.BadRequest();
            DateOnly? from=null,to=null;
            if(q.TryGetValue("from",out var a)) {if(!Parse(a.ToString(),out var d))return Results.BadRequest();from=d;}
            if(q.TryGetValue("to",out var b)) {if(!Parse(b.ToString(),out var d))return Results.BadRequest();to=d;}
            if(from.HasValue && to.HasValue && from>=to)return Results.BadRequest();
            var action=q["action"].FirstOrDefault();var result=q["result"].FirstOrDefault();
            if(action is {Length: > 80} || result is not null and not ("SUCCESS" or "REJECTED" or "FAILURE"))return Results.BadRequest();
            h.Response.Headers.CacheControl="no-store";return Results.Ok(await f.AuditAsync(page,size,from,to,action,result,h.RequestAborted));
        }).Produces<AuditPage>();
    }
    private static bool Range(HttpContext h,string[] allowed,out DateOnly from,out DateOnly to)
    {
        from=default;to=default;var q=h.Request.Query;
        return !q.Any(x=>x.Value.Count!=1 || !allowed.Contains(x.Key,StringComparer.Ordinal)) && Parse(q["from"].FirstOrDefault(),out from) && Parse(q["to"].FirstOrDefault(),out to) && from<to && to.DayNumber-from.DayNumber<=366;
    }
    private static bool Parse(string? s,out DateOnly value)=>DateOnly.TryParseExact(s,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out value);
}
