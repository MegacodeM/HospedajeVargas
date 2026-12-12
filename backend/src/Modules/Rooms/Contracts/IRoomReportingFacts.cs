using System.Data.Common;
namespace Hv.Rooms.Contracts;
public interface IRoomReportingFacts
{
    Task PopulateAsync(DbConnection connection,DbTransaction transaction,DateOnly from,DateOnly to,CancellationToken ct);
}
