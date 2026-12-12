using Hv.Notifications.Application;
using Hv.Notifications.Contracts;
using Npgsql;
using NpgsqlTypes;

namespace Hv.Notifications.Infrastructure;

public sealed class NotificationsStore(NpgsqlDataSource source) : INotificationsStore
{
    public async Task ConsumeAsync(Guid eventId, Guid resourceId, string kind, string message, IReadOnlyCollection<Guid> recipients, CancellationToken ct)
    {
        await using var connection = await source.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        await using var gate = new NpgsqlCommand("""
            INSERT INTO notifications.consumed_events(event_id,consumer,processed_at,outcome)
            VALUES (@event,'Notifications',clock_timestamp(),@outcome) ON CONFLICT DO NOTHING RETURNING event_id
            """, connection, tx);
        gate.Parameters.AddWithValue("event", eventId);
        gate.Parameters.AddWithValue("outcome", recipients.Count == 0 ? "NO_ELIGIBLE_RECIPIENT" : "DELIVERED");
        if (await gate.ExecuteScalarAsync(ct) is not null)
        {
            await using var insert = new NpgsqlCommand("""
                INSERT INTO notifications.notifications(id,event_id,recipient_id,kind,resource_id,message,created_at)
                SELECT gen_random_uuid(),@event,r,@kind,@resource,@message,clock_timestamp() FROM unnest(@recipients) AS r
                ON CONFLICT(event_id,recipient_id) DO NOTHING
                """, connection, tx);
            insert.Parameters.AddWithValue("event", eventId); insert.Parameters.AddWithValue("kind", kind);
            insert.Parameters.AddWithValue("resource", resourceId); insert.Parameters.AddWithValue("message", message);
            insert.Parameters.AddWithValue("recipients", NpgsqlDbType.Array | NpgsqlDbType.Uuid, recipients.Distinct().ToArray());
            await insert.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
    }

    public async Task<NotificationPage> ListOwnAsync(Guid userId, int page, int pageSize, bool? unread, CancellationToken ct)
    {
        await using var connection = await source.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);
        const string filter = "recipient_id=@user AND (@unread IS NULL OR (read_at IS NULL)=@unread)";
        await using var count = new NpgsqlCommand($"SELECT count(*) FROM notifications.notifications WHERE {filter}", connection, tx);
        count.Parameters.AddWithValue("user", userId); count.Parameters.AddWithValue("unread", NpgsqlDbType.Boolean, (object?)unread ?? DBNull.Value);
        var total = (long)(await count.ExecuteScalarAsync(ct))!;
        await using var command = new NpgsqlCommand($"SELECT id,kind,message,resource_id,created_at,read_at FROM notifications.notifications WHERE {filter} ORDER BY created_at DESC,id DESC LIMIT @limit OFFSET @offset", connection, tx);
        command.Parameters.AddWithValue("user", userId); command.Parameters.AddWithValue("unread", NpgsqlDbType.Boolean, (object?)unread ?? DBNull.Value);
        command.Parameters.AddWithValue("limit", pageSize); command.Parameters.AddWithValue("offset", ((long)page-1)*pageSize);
        var items = new List<NotificationView>();
        await using (var reader = await command.ExecuteReaderAsync(ct)) while (await reader.ReadAsync(ct)) items.Add(Read(reader));
        await tx.CommitAsync(ct);
        return new(items, page, pageSize, total);
    }

    public async Task<NotificationView?> MarkOwnReadAsync(Guid userId, Guid id, CancellationToken ct)
    {
        await using var connection = await source.OpenConnectionAsync(ct);
        await using var command = new NpgsqlCommand("""
            UPDATE notifications.notifications SET read_at=COALESCE(read_at, GREATEST(clock_timestamp(),created_at))
            WHERE id=@id AND recipient_id=@user RETURNING id,kind,message,resource_id,created_at,read_at
            """, connection);
        command.Parameters.AddWithValue("id", id); command.Parameters.AddWithValue("user", userId);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? Read(reader) : null;
    }
    private static NotificationView Read(NpgsqlDataReader r) => new(r.GetGuid(0),r.GetString(1),r.GetString(2),r.GetGuid(3),r.GetFieldValue<DateTimeOffset>(4),r.IsDBNull(5)?null:r.GetFieldValue<DateTimeOffset>(5));
}
