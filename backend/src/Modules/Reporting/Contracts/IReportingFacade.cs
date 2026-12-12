namespace Hv.Reporting.Contracts;

public sealed record OccupancyReport(DateOnly From,DateOnly To,long OccupiedRoomNights,long EligibleRoomNights,string? Percentage,DateTimeOffset AsOf);
public sealed record RevenueReport(DateOnly From,DateOnly To,string Gross,string Reversed,string Net,string Currency,string Mode,DateTimeOffset AsOf);
public sealed record ReservationGroup(string Status,string Channel,long Count);
public sealed record ReservationsReport(DateOnly From,DateOnly To,IReadOnlyList<ReservationGroup> Groups,DateTimeOffset AsOf);
public sealed record AuditView(Guid Id,Guid? ActorId,string Role,string Action,Guid? ResourceId,DateTimeOffset At,string Result,string CorrelationId);
public sealed record AuditPage(IReadOnlyList<AuditView> Items,int Page,int PageSize,long Total);
public interface IReportingFacade
{
    Task<OccupancyReport?> OccupancyAsync(DateOnly from,DateOnly to,CancellationToken ct);
    Task<RevenueReport> RevenueAsync(DateOnly from,DateOnly to,CancellationToken ct);
    Task<ReservationsReport> ReservationsAsync(DateOnly from,DateOnly to,string? status,string? channel,CancellationToken ct);
    Task<AuditPage> AuditAsync(int page,int size,DateOnly? from,DateOnly? to,string? action,string? result,CancellationToken ct);
}
