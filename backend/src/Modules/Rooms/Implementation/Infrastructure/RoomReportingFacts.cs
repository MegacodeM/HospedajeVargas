using System.Data.Common;
using Hv.Rooms.Contracts;
using Npgsql;
namespace Hv.Rooms.Infrastructure;
public sealed class RoomReportingFacts : IRoomReportingFacts
{
    public async Task PopulateAsync(DbConnection connection,DbTransaction transaction,DateOnly from,DateOnly to,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("""
            INSERT INTO pg_temp.hv_report_rooms(room_id,night,active,blocked)
            SELECT r.id,n.night,
              COALESCE((SELECT h.active FROM rooms.inventory_history h WHERE h.room_id=r.id AND h.effective_at<=n.cutoff ORDER BY h.effective_at DESC,h.sequence DESC LIMIT 1),false),
              EXISTS(SELECT 1 FROM rooms.operational_blocks b WHERE b.room_id=r.id AND b.created_at<=n.cutoff AND (b.closed_at IS NULL OR b.closed_at>n.cutoff)
                AND (b.kind='CRITICO' OR (b.kind='PLANIFICADO' AND n.night>=b.start_date AND n.night<b.end_date)))
            FROM rooms.rooms r CROSS JOIN (SELECT d::date night,((d::date+1)::timestamp AT TIME ZONE 'America/Lima') cutoff FROM generate_series(@from::date,@to::date-1,interval '1 day') d) n
            """,(NpgsqlConnection)connection,(NpgsqlTransaction)transaction);
        cmd.Parameters.AddWithValue("from",from);cmd.Parameters.AddWithValue("to",to);await cmd.ExecuteNonQueryAsync(ct);
    }
}
