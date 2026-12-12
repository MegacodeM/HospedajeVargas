using System.Data;
using System.Globalization;
using Hv.Reporting.Contracts;
using Hv.Rooms.Contracts;
using Hv.Reservations.Contracts;
using Hv.Billing.Contracts;
using Npgsql;
using NpgsqlTypes;

namespace HospedajeVargas.Api.Orchestration;

// El host compone hechos entre esquemas en una misma instantánea de lectura.
public sealed class ReportingCoordinator(NpgsqlDataSource source,IRoomReportingFacts rooms,IReservationReportingFacts reservations,ICashReportingFacts cash) : IReportingFacade
{
    private static readonly CultureInfo Format=CultureInfo.InvariantCulture;
    private static string Money(decimal value)=>value.ToString("F2",Format);
    private static async Task<DateTimeOffset> Clock(NpgsqlConnection c,NpgsqlTransaction tx,CancellationToken ct)
    { await using var cmd=new NpgsqlCommand("SELECT transaction_timestamp()",c,tx); return await cmd.ExecuteScalarAsync(ct) is DateTime dt ? new DateTimeOffset(DateTime.SpecifyKind(dt,DateTimeKind.Utc)) : throw new InvalidOperationException(); }
    public async Task<OccupancyReport?> OccupancyAsync(DateOnly from,DateOnly to,CancellationToken ct)
    {
        await using var c=await source.OpenConnectionAsync(ct); await using var tx=await c.BeginTransactionAsync(IsolationLevel.RepeatableRead,ct);
        var asOf=await Clock(c,tx,ct); var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(asOf,TimeZoneInfo.FindSystemTimeZoneById("America/Lima")).DateTime);
        if(to>today) return null;
        await using(var setup=new NpgsqlCommand("CREATE TEMP TABLE hv_report_rooms(room_id uuid NOT NULL,night date NOT NULL,active boolean NOT NULL,blocked boolean NOT NULL,PRIMARY KEY(room_id,night)) ON COMMIT DROP; CREATE TEMP TABLE hv_report_occupied(room_id uuid NOT NULL,night date NOT NULL,PRIMARY KEY(room_id,night)) ON COMMIT DROP",c,tx))await setup.ExecuteNonQueryAsync(ct);
        await rooms.PopulateAsync(c,tx,from,to,ct);await reservations.PopulateOccupiedAsync(c,tx,from,to,ct);
        await using var cmd=new NpgsqlCommand("""
            SELECT count(*) FILTER(WHERE o.room_id IS NOT NULL),count(*) FILTER(WHERE o.room_id IS NOT NULL OR (r.active AND NOT r.blocked))
            FROM pg_temp.hv_report_rooms r LEFT JOIN pg_temp.hv_report_occupied o USING(room_id,night)
            """,c,tx);
        await using var reader=await cmd.ExecuteReaderAsync(ct); await reader.ReadAsync(ct);
        var occupied=reader.GetInt64(0);var eligible=reader.GetInt64(1);await reader.CloseAsync();await tx.CommitAsync(ct);
        return new(from,to,occupied,eligible,eligible==0?null:Money(100m*occupied/eligible),asOf);
    }
    public async Task<RevenueReport> RevenueAsync(DateOnly from,DateOnly to,CancellationToken ct)
    {
        await using var c=await source.OpenConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(IsolationLevel.RepeatableRead,ct);var asOf=await Clock(c,tx,ct);
        var facts=await cash.SumAsync(c,tx,from,to,ct);var gross=facts.Gross;var reversed=facts.Reversed;await tx.CommitAsync(ct);
        return new(from,to,Money(gross),Money(reversed),Money(gross-reversed),"PEN","SIMULADO",asOf);
    }
    public async Task<ReservationsReport> ReservationsAsync(DateOnly from,DateOnly to,string? status,string? channel,CancellationToken ct)
    {
        await using var c=await source.OpenConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(IsolationLevel.RepeatableRead,ct);var asOf=await Clock(c,tx,ct);
        var groups=await reservations.GroupsAsync(c,tx,from,to,status,channel,ct);
        await tx.CommitAsync(ct);return new(from,to,groups.Select(x=>new ReservationGroup(x.Status,x.Channel,x.Count)).ToArray(),asOf);
    }
    public async Task<AuditPage> AuditAsync(int page,int size,DateOnly? from,DateOnly? to,string? action,string? result,CancellationToken ct)
    {
        await using var c=await source.OpenConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(IsolationLevel.RepeatableRead,ct);
        const string where="(@from IS NULL OR at>=(@from::date::timestamp AT TIME ZONE 'America/Lima')) AND (@to IS NULL OR at<(@to::date::timestamp AT TIME ZONE 'America/Lima')) AND (@action IS NULL OR action=@action) AND (@result IS NULL OR outcome=@result)";
        void Parameters(NpgsqlCommand x) {x.Parameters.AddWithValue("from",NpgsqlDbType.Date,(object?)from??DBNull.Value);x.Parameters.AddWithValue("to",NpgsqlDbType.Date,(object?)to??DBNull.Value);x.Parameters.AddWithValue("action",NpgsqlDbType.Text,(object?)action??DBNull.Value);x.Parameters.AddWithValue("result",NpgsqlDbType.Text,(object?)result??DBNull.Value);}
        await using var count=new NpgsqlCommand($"SELECT count(*) FROM reporting.audit_entries WHERE {where}",c,tx);Parameters(count);var total=(long)(await count.ExecuteScalarAsync(ct))!;
        await using var cmd=new NpgsqlCommand($"SELECT id,actor_id,role,action,resource_id,at,outcome,correlation_id FROM reporting.audit_entries WHERE {where} ORDER BY at DESC,id DESC LIMIT @limit OFFSET @offset",c,tx);Parameters(cmd);
        cmd.Parameters.AddWithValue("limit",size);cmd.Parameters.AddWithValue("offset",((long)page-1)*size);var items=new List<AuditView>();
        await using(var r=await cmd.ExecuteReaderAsync(ct))while(await r.ReadAsync(ct))items.Add(new(r.GetGuid(0),r.IsDBNull(1)?null:r.GetGuid(1),r.GetString(2),r.GetString(3),r.IsDBNull(4)?null:r.GetGuid(4),r.GetFieldValue<DateTimeOffset>(5),r.GetString(6),r.GetString(7)));
        await tx.CommitAsync(ct);return new(items,page,size,total);
    }
}
