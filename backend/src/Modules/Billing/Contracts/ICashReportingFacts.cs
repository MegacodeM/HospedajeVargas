using System.Data.Common;
namespace Hv.Billing.Contracts;
public sealed record CashReportingFacts(decimal Gross,decimal Reversed);
public interface ICashReportingFacts
{
    Task<CashReportingFacts> SumAsync(DbConnection connection,DbTransaction transaction,DateOnly from,DateOnly to,CancellationToken ct);
}
