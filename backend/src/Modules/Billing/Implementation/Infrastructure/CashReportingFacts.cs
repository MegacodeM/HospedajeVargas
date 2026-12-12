using System.Data.Common;
using Hv.Billing.Contracts;
using Npgsql;
namespace Hv.Billing.Infrastructure;
public sealed class CashReportingFactsReader : ICashReportingFacts
{
    public async Task<CashReportingFacts> SumAsync(DbConnection connection,DbTransaction transaction,DateOnly from,DateOnly to,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("""
            SELECT COALESCE((SELECT sum(amount) FROM billing.payment_attempts WHERE status='APROBADO' AND recorded_at>=(@from::date::timestamp AT TIME ZONE 'America/Lima') AND recorded_at<(@to::date::timestamp AT TIME ZONE 'America/Lima')),0),
                   COALESCE((SELECT sum(amount) FROM billing.payment_reversals WHERE recorded_at>=(@from::date::timestamp AT TIME ZONE 'America/Lima') AND recorded_at<(@to::date::timestamp AT TIME ZONE 'America/Lima')),0)
            """,(NpgsqlConnection)connection,(NpgsqlTransaction)transaction);
        cmd.Parameters.AddWithValue("from",from);cmd.Parameters.AddWithValue("to",to);await using var r=await cmd.ExecuteReaderAsync(ct);await r.ReadAsync(ct);return new(r.GetDecimal(0),r.GetDecimal(1));
    }
}
