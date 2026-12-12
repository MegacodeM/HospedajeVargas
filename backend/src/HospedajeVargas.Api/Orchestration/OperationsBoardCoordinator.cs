using System.Data;
using Hv.Reservations.Contracts;
using Hv.Rooms.Contracts;
using Hv.Website.Contracts;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HospedajeVargas.Api.Orchestration;

public sealed record OperationsBoardView(IReadOnlyList<RoomView> Rooms,IReadOnlyList<ReservationView> Arrivals,IReadOnlyList<ReservationView> Departures,
    IReadOnlyList<CleaningTaskView> Tasks,IReadOnlyList<IncidentView> Incidents,IReadOnlyList<BoardConflict> Conflicts,DateTimeOffset AsOf,int Page,int PageSize,int Total);
public interface IOperationsBoard
{
    Task<OperationsBoardView> GetAsync(DateOnly? date,int page,int pageSize,CancellationToken ct);
}
public static class OperationsBoardRules
{
    public static bool IsOverdue(DateOnly departure,DateOnly today,TimeOnly localTime,TimeOnly checkoutBy)=>
        departure<today || (departure==today && localTime>checkoutBy);
}
public sealed class OperationsBoardCoordinator(NpgsqlConnection connection,DbContext[] contexts,IOperationsBoardRooms rooms,IOperationsBoardReservations reservations,IWebsiteFacade website) : IOperationsBoard
{
    public async Task<OperationsBoardView> GetAsync(DateOnly? date,int page,int pageSize,CancellationToken ct)
    {
        if(connection.State!=ConnectionState.Open)await connection.OpenAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead,ct);
        try
        {
            foreach(var context in contexts)await context.Database.UseTransactionAsync(tx,ct);
            await using var clock=new NpgsqlCommand("SELECT clock_timestamp()",connection,tx);
            var asOf=new DateTimeOffset(DateTime.SpecifyKind((DateTime)(await clock.ExecuteScalarAsync(ct))!,DateTimeKind.Utc));
            var local=TimeZoneInfo.ConvertTime(asOf,TimeZoneInfo.FindSystemTimeZoneById("America/Lima")).DateTime;
            var today=DateOnly.FromDateTime(local);
            var selected=date??today;
            var roomPage=await rooms.PageAsync(page,pageSize,asOf,ct);
            var ids=roomPage.Rooms.Select(x=>x.Id).ToArray();
            var details=await rooms.DetailsAsync(ids,asOf,ct);
            var booked=await reservations.ForRoomsAsync(ids,asOf,ct);
            var policyVersions=booked.Where(x=>x.Status=="CHECK_IN" && x.Departure==today).Select(x=>x.PolicyVersion).Distinct().ToArray();
            var checkoutTimes=await website.CheckoutTimesAsync(policyVersions,ct);
            if(policyVersions.Any(x=>!checkoutTimes.ContainsKey(x)))throw new ReservationFault(503);
            var arriving=booked.Where(x=>x.Arrival==selected && x.Status is "PENDIENTE" or "CONFIRMADA" or "CHECK_IN")
                .OrderBy(x=>x.Arrival).ThenBy(x=>x.Id).ToArray();
            var departing=booked.Where(x=>x.Departure==selected || (selected==today && x.Status=="CHECK_IN" && x.Departure<today))
                .OrderBy(x=>x.Departure).ThenBy(x=>x.Id).ToArray();
            var next=booked.Where(x=>x.Arrival>=today && x.Status is "PENDIENTE" or "CONFIRMADA")
                .GroupBy(x=>x.RoomId).ToDictionary(g=>g.Key,g=>g.Min(x=>x.Arrival));
            var tasks=details.Tasks.Select(x=>new CleaningTaskView(x.Id,x.RoomId,x.RoomNumber,x.AssigneeId,x.Status,x.StartedAt,x.CompletedAt,next.TryGetValue(x.RoomId,out var n)?n:null,x.Version)).ToArray();
            var conflicts=new List<BoardConflict>();
            foreach(var block in details.Blocks)
                if(block.StartDate<=selected && (block.Kind=="CRITICO" || (block.EndDate is DateOnly end && selected<end)))
                    conflicts.Add(new(block.RoomId,"BLOCKED_FOR_DATE"));
            var activeIds=booked.Select(x=>x.Id).ToHashSet();
            foreach(var impact in details.Impacts.Where(x=>activeIds.Contains(x.ReservationId)))conflicts.Add(new(impact.RoomId,"AFFECTED_RESERVATION"));
            foreach(var stay in booked.Where(x=>x.Status=="CHECK_IN" && (x.Departure<today ||
                (x.Departure==today && OperationsBoardRules.IsOverdue(x.Departure,today,TimeOnly.FromDateTime(local),checkoutTimes[x.PolicyVersion])))))
                conflicts.Add(new(stay.RoomId,"OVERDUE_STAY"));
            var distinct=conflicts.Distinct().OrderBy(x=>x.RoomId).ThenBy(x=>x.Code,StringComparer.Ordinal).ToArray();
            await tx.CommitAsync(ct);
            return new(roomPage.Rooms,arriving,departing,tasks,details.Incidents,distinct,asOf,page,pageSize,roomPage.Total);
        }
        catch {await tx.RollbackAsync(CancellationToken.None);throw;}
        finally {foreach(var context in contexts)await context.Database.UseTransactionAsync(null,CancellationToken.None);}
    }
}
