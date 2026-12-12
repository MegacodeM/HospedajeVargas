using System.Data.Common;
namespace Hv.Reservations.Contracts;
public sealed record ReservationReportingGroup(string Status,string Channel,long Count);
public interface IReservationReportingFacts
{
    Task PopulateOccupiedAsync(DbConnection connection,DbTransaction transaction,DateOnly from,DateOnly to,CancellationToken ct);
    Task<IReadOnlyList<ReservationReportingGroup>> GroupsAsync(DbConnection connection,DbTransaction transaction,DateOnly from,DateOnly to,string? status,string? channel,CancellationToken ct);
}
