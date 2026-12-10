using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace Hv.BuildingBlocks.Events;

public sealed class OutboxStore
{
    internal static string Schema(OutboxProducer producer) => producer switch
    {
        OutboxProducer.Rooms => "rooms", OutboxProducer.Reservations => "reservations",
        OutboxProducer.Billing => "billing", OutboxProducer.Website => "website",
        _ => throw new ArgumentOutOfRangeException(nameof(producer))
    };

    public async Task AppendAsync(OutboxProducer producer, NpgsqlConnection connection, NpgsqlTransaction transaction,
        OutboxEnvelope envelope, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        if (!ReferenceEquals(transaction.Connection, connection)) throw new ArgumentException("La transacción debe compartir la conexión.");
        if (envelope.EventId == Guid.Empty || envelope.ResourceId == Guid.Empty || envelope.CorrelationId == Guid.Empty ||
            envelope.RecipientIds.Any(id => id == Guid.Empty) || envelope.Payload is null) throw new ArgumentException("Evento inválido.");
        var consumer = OutboxRouting.Resolve(producer, envelope.Type);
        if (envelope.Type == OutboxEventType.PublicProjectionChanged &&
            (envelope.Payload.Projection is null || envelope.Payload.ProjectionVersion is null or <= 0))
            throw new ArgumentException("La proyección y versión son obligatorias.");
        var schema = Schema(producer);
        await using var command = new NpgsqlCommand($"""
            INSERT INTO {schema}.outbox_events(id,type,schema_version,occurred_at,resource_id,correlation_id,payload,recipient_ids)
            VALUES (@id,@type,1,@at,@resource,@correlation,@payload,@recipients);
            INSERT INTO {schema}.outbox_deliveries(event_id,consumer,state,attempts,next_attempt_at)
            VALUES (@id,@consumer,'PENDING',0,clock_timestamp());
            """, connection, transaction);
        command.Parameters.AddWithValue("id", envelope.EventId);
        command.Parameters.AddWithValue("type", envelope.Type.ToString());
        command.Parameters.AddWithValue("at", envelope.OccurredAt.ToUniversalTime());
        command.Parameters.AddWithValue("resource", envelope.ResourceId);
        command.Parameters.AddWithValue("correlation", envelope.CorrelationId.ToString("D"));
        command.Parameters.AddWithValue("payload", NpgsqlDbType.Jsonb, JsonSerializer.Serialize(envelope.Payload));
        command.Parameters.AddWithValue("recipients", envelope.RecipientIds.Distinct().ToArray());
        command.Parameters.AddWithValue("consumer", consumer.ToString());
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<long> IncrementProjectionAsync(OutboxProducer producer, ProjectionName projection,
        NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken = default)
    {
        if (!ReferenceEquals(transaction.Connection, connection)) throw new ArgumentException("La transacción debe compartir la conexión.");
        var allowed = (producer, projection) switch
        {
            (OutboxProducer.Rooms or OutboxProducer.Billing, ProjectionName.Catalog) => true,
            (OutboxProducer.Website, ProjectionName.Website or ProjectionName.Services or ProjectionName.Gallery) => true,
            _ => false
        };
        if (!allowed) throw new ArgumentException("Proyección no perteneciente al productor.");
        await using var command = new NpgsqlCommand($"UPDATE {Schema(producer)}.projection_versions SET version=version+1 WHERE name=@name RETURNING version", connection, transaction);
        command.Parameters.AddWithValue("name", projection.ToString().ToLowerInvariant());
        return (long)(await command.ExecuteScalarAsync(cancellationToken) ?? throw new InvalidOperationException("Versión de proyección ausente."));
    }

    public async Task<IReadOnlyList<OutboxLease>> ClaimAsync(OutboxProducer producer, OutboxConsumer consumer,
        NpgsqlConnection connection, string owner, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(consumer) || !Guid.TryParse(owner, out _)) throw new ArgumentException("Consumidor o propietario inválido.");
        var schema = Schema(producer);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using var command = new NpgsqlCommand($"""
            UPDATE {schema}.outbox_deliveries SET state='FAILED_REQUIRES_REVIEW',lease_owner=NULL,lease_token=NULL,lease_until=NULL,last_error_code='LEASE_EXHAUSTED'
              WHERE consumer=@consumer AND state='LEASED' AND lease_until<=clock_timestamp() AND attempts>=10;
            WITH candidates AS (
              SELECT event_id, consumer FROM {schema}.outbox_deliveries
              WHERE consumer=@consumer AND attempts<10 AND
                ((state='PENDING' AND next_attempt_at<=clock_timestamp()) OR (state='LEASED' AND lease_until<=clock_timestamp()))
              ORDER BY next_attempt_at,event_id LIMIT 50 FOR UPDATE SKIP LOCKED
            ), claimed AS (
              UPDATE {schema}.outbox_deliveries d SET state='LEASED',attempts=d.attempts+1,lease_owner=@owner,
                lease_token=gen_random_uuid(),lease_until=clock_timestamp()+interval '30 seconds'
              FROM candidates c WHERE d.event_id=c.event_id AND d.consumer=c.consumer
              RETURNING d.event_id,d.consumer,d.lease_token,d.attempts
            ) SELECT c.event_id,c.lease_token,c.attempts,e.type,e.resource_id,e.correlation_id,e.payload::text,e.recipient_ids
              FROM claimed c JOIN {schema}.outbox_events e ON e.id=c.event_id;
            """, connection, transaction);
        command.Parameters.AddWithValue("consumer", consumer.ToString()); command.Parameters.AddWithValue("owner", owner);
        var results = new List<OutboxLease>();
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
                results.Add(new OutboxLease(producer, reader.GetGuid(0), consumer, reader.GetGuid(1), reader.GetInt32(2),
                    Enum.Parse<OutboxEventType>(reader.GetString(3)), reader.GetGuid(4), Guid.Parse(reader.GetString(5)),
                    JsonSerializer.Deserialize<OutboxPayload>(reader.GetString(6))!, reader.GetFieldValue<Guid[]>(7)));
        }
        await transaction.CommitAsync(cancellationToken);
        return results;
    }

    public Task<bool> AcknowledgeAsync(OutboxLease lease, NpgsqlConnection connection, CancellationToken cancellationToken = default) =>
        ChangeLeaseAsync(lease, connection, "state='DELIVERED',delivered_at=clock_timestamp(),lease_owner=NULL,lease_token=NULL,lease_until=NULL", null, cancellationToken);

    public Task<bool> RenewAsync(OutboxLease lease, NpgsqlConnection connection, CancellationToken cancellationToken = default) =>
        ChangeLeaseAsync(lease, connection, "lease_until=clock_timestamp()+interval '30 seconds'", null, cancellationToken);

    public Task<bool> FailAsync(OutboxLease lease, NpgsqlConnection connection, DeliveryError error, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(error)) throw new ArgumentOutOfRangeException(nameof(error));
        return ChangeLeaseAsync(lease, connection, "state=CASE WHEN attempts>=10 THEN 'FAILED_REQUIRES_REVIEW' ELSE 'PENDING' END,next_attempt_at=clock_timestamp()+make_interval(secs => LEAST(60,power(2,attempts))::int),last_error_code=@error,lease_owner=NULL,lease_token=NULL,lease_until=NULL", error.ToString(), cancellationToken);
    }

    private static async Task<bool> ChangeLeaseAsync(OutboxLease lease, NpgsqlConnection connection, string assignment,
        string? error, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand($"UPDATE {Schema(lease.Producer)}.outbox_deliveries SET {assignment} WHERE event_id=@id AND consumer=@consumer AND state='LEASED' AND lease_token=@token AND lease_until>clock_timestamp()", connection);
        command.Parameters.AddWithValue("id", lease.EventId); command.Parameters.AddWithValue("consumer", lease.Consumer.ToString());
        command.Parameters.AddWithValue("token", lease.Token); if (error is not null) command.Parameters.AddWithValue("error", error);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }
}
