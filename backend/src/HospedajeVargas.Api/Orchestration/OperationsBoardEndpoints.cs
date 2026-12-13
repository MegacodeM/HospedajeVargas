using System.Globalization;
using Hv.Reservations.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace HospedajeVargas.Api.Orchestration;
public static class OperationsBoardEndpoints
{
    public static void MapOperationsBoard(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/v1/operations/board",async(HttpContext h,IOperationsBoard board)=>
        {
            var q=h.Request.Query;
            if(q.Any(x=>x.Value.Count!=1 || x.Key is not ("date" or "page" or "pageSize")) ||
               !int.TryParse(q["page"].FirstOrDefault()??"1",out var page) || page<1 ||
               !int.TryParse(q["pageSize"].FirstOrDefault()??"20",out var size) || size is <1 or >50)return Results.BadRequest();
            DateOnly? date=null;
            if(q.TryGetValue("date",out var raw))
            {
                if(!DateOnly.TryParseExact(raw,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var parsed))return Results.BadRequest();
                date=parsed;
            }
            h.Response.Headers.CacheControl="no-store";
            try{return Results.Ok(await board.GetAsync(date,page,size,h.RequestAborted));}
            catch(ReservationFault e){return Results.StatusCode(e.Status);}
        }).RequireAuthorization(p=>p.RequireRole("ADMIN","RECEPTIONIST")).Produces<OperationsBoardView>();
    }
}
