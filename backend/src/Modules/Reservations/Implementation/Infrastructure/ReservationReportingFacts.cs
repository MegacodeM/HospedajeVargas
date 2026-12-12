using System.Data.Common;
using Hv.Reservations.Contracts;
using Npgsql;
using NpgsqlTypes;
namespace Hv.Reservations.Infrastructure;
public sealed class ReservationReportingFacts : IReservationReportingFacts
{
    public async Task PopulateOccupiedAsync(DbConnection connection,DbTransaction transaction,DateOnly from,DateOnly to,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("""
            INSERT INTO pg_temp.hv_report_occupied(room_id,night)
            SELECT DISTINCT s.room_id,n.night FROM reservations.stays s
            JOIN (SELECT d::date night,((d::date+1)::timestamp AT TIME ZONE 'America/Lima') cutoff FROM generate_series(@from::date,@to::date-1,interval '1 day') d) n
              ON s.checked_in_at<n.cutoff AND (s.checked_out_at IS NULL OR s.checked_out_at>=n.cutoff)
            """,(NpgsqlConnection)connection,(NpgsqlTransaction)transaction);
        cmd.Parameters.AddWithValue("from",from);cmd.Parameters.AddWithValue("to",to);await cmd.ExecuteNonQueryAsync(ct);
    }
    public async Task<IReadOnlyList<ReservationReportingGroup>> GroupsAsync(DbConnection connection,DbTransaction transaction,DateOnly from,DateOnly to,string? status,string? channel,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("""
            SELECT status,channel,count(*) FROM reservations.reservations WHERE created_at>=(@from::date::timestamp AT TIME ZONE 'America/Lima')
              AND created_at<(@to::date::timestamp AT TIME ZONE 'America/Lima') AND (@status IS NULL OR status=@status) AND (@channel IS NULL OR channel=@channel)
            GROUP BY status,channel ORDER BY status,channel
            """,(NpgsqlConnection)connection,(NpgsqlTransaction)transaction);
        cmd.Parameters.AddWithValue("from",from);cmd.Parameters.AddWithValue("to",to);
        cmd.Parameters.AddWithValue("status",NpgsqlDbType.Text,(object?)status??DBNull.Value);cmd.Parameters.AddWithValue("channel",NpgsqlDbType.Text,(object?)channel??DBNull.Value);
        var result=new List<ReservationReportingGroup>();await using var r=await cmd.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))result.Add(new(r.GetString(0),r.GetString(1),r.GetInt64(2)));return result;
    }
}
