using HospedajeVargas.Api.MigrationRunner;
using HospedajeVargas.Api.Jobs;
using Hv.BuildingBlocks.Events;
using Hv.Rooms.Infrastructure.Outbox;
using Hv.Reservations.Infrastructure.Outbox;
using Hv.Billing.Infrastructure.Outbox;
using Hv.Website.Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;
using Microsoft.Extensions.Logging.Abstractions;

namespace Hv.IntegrationTests;

public class OutboxIntegrationTests
{
    [Fact]
    public async Task Transaction_leases_retries_deduplication_and_versions_survive_failures()
    {
        await using var postgres = new PostgreSqlBuilder().WithImage("postgres:18.1")
            .WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(create =>
            {
                foreach (var bindings in create.HostConfig.PortBindings.Values)
                    foreach (var binding in bindings) binding.HostIP = "127.0.0.1";
            }).Build();
        await postgres.StartAsync();
        var connectionString = postgres.GetConnectionString();
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await new NpgsqlCommand("CREATE SCHEMA rooms; CREATE SCHEMA reservations; CREATE SCHEMA billing; CREATE SCHEMA website; CREATE ROLE hv_runtime NOLOGIN;", connection).ExecuteNonQueryAsync();
        await using var migratorConnection = new NpgsqlConnection(connectionString);
        await using var rooms = new RoomsOutboxDbContext(new DbContextOptionsBuilder<RoomsOutboxDbContext>().UseNpgsql(migratorConnection, x => x.MigrationsHistoryTable("__test_history", "rooms")).Options);
        await using var reservations = new ReservationsOutboxDbContext(new DbContextOptionsBuilder<ReservationsOutboxDbContext>().UseNpgsql(migratorConnection, x => x.MigrationsHistoryTable("__test_history", "reservations")).Options);
        await using var billing = new BillingOutboxDbContext(new DbContextOptionsBuilder<BillingOutboxDbContext>().UseNpgsql(migratorConnection, x => x.MigrationsHistoryTable("__test_history", "billing")).Options);
        await using var website = new WebsiteOutboxDbContext(new DbContextOptionsBuilder<WebsiteOutboxDbContext>().UseNpgsql(migratorConnection, x => x.MigrationsHistoryTable("__test_history", "website")).Options);
        await ReleaseMigrationRunner.RunAsync(migratorConnection, [rooms, reservations, billing, website]);
        await new NpgsqlCommand("CREATE TABLE rooms.spike_business(id uuid PRIMARY KEY); CREATE SCHEMA consumer_spike; CREATE TABLE consumer_spike.dedupe(event_id uuid PRIMARY KEY); CREATE TABLE consumer_spike.effects(event_id uuid PRIMARY KEY)", connection).ExecuteNonQueryAsync();
        var store = new OutboxStore();
        var owner1 = Guid.NewGuid().ToString(); var owner2 = Guid.NewGuid().ToString();
        var rolledBack = Event();
        await using (var transaction = await connection.BeginTransactionAsync())
        {
            await new NpgsqlCommand($"INSERT INTO rooms.spike_business VALUES ('{rolledBack.ResourceId}')", connection, transaction).ExecuteNonQueryAsync();
            var version = await store.IncrementProjectionAsync(OutboxProducer.Rooms, ProjectionName.Catalog, connection, transaction);
            await store.AppendAsync(OutboxProducer.Rooms, connection, transaction, rolledBack with { Payload = new OutboxPayload(Projection: ProjectionName.Catalog, ProjectionVersion: version) });
            await transaction.RollbackAsync();
        }
        Assert.Equal(0L, await Scalar(connection, "SELECT count(*) FROM rooms.outbox_events"));
        Assert.Equal(0L, await Scalar(connection, "SELECT count(*) FROM rooms.spike_business"));
        Assert.Equal(1L, await Scalar(connection, "SELECT version FROM rooms.projection_versions WHERE name='catalog'"));
        var first = Event(); var second = Event();
        await using (var transaction = await connection.BeginTransactionAsync())
        {
            await new NpgsqlCommand($"INSERT INTO rooms.spike_business VALUES ('{first.ResourceId}')", connection, transaction).ExecuteNonQueryAsync();
            var version = await store.IncrementProjectionAsync(OutboxProducer.Rooms, ProjectionName.Catalog, connection, transaction);
            await store.AppendAsync(OutboxProducer.Rooms, connection, transaction, first with { Payload = new OutboxPayload(Projection: ProjectionName.Catalog, ProjectionVersion: version) });
            await store.AppendAsync(OutboxProducer.Rooms, connection, transaction, second with { Payload = new OutboxPayload(Projection: ProjectionName.Catalog, ProjectionVersion: version) });
            await transaction.CommitAsync();
        }
        Assert.Equal(2L, await Scalar(connection, "SELECT count(*) FROM rooms.outbox_events"));
        Assert.Equal(1L, await Scalar(connection, "SELECT count(*) FROM rooms.spike_business"));
        Assert.Equal(2L, await Scalar(connection, "SELECT version FROM rooms.projection_versions WHERE name='catalog'"));
        await using var claimant1 = new NpgsqlConnection(connectionString); await claimant1.OpenAsync();
        await using var claimant2 = new NpgsqlConnection(connectionString); await claimant2.OpenAsync();
        var claims = await Task.WhenAll(store.ClaimAsync(OutboxProducer.Rooms, OutboxConsumer.CacheInvalidation, claimant1, owner1),
            store.ClaimAsync(OutboxProducer.Rooms, OutboxConsumer.CacheInvalidation, claimant2, owner2));
        var leases = claims.SelectMany(x => x).ToArray();
        Assert.Equal(2, leases.Length); Assert.Equal(2, leases.Select(x => x.EventId).Distinct().Count());
        var firstLease = leases.Single(x => x.EventId == first.EventId);
        var secondLease = leases.Single(x => x.EventId == second.EventId);
        // El consumidor de prueba confirma el efecto antes del ACK; duplicar no duplica el efecto.
        await Effect(connection, firstLease.EventId);
        await Expire(connection, firstLease.EventId);
        Assert.False(await store.AcknowledgeAsync(firstLease, connection));
        var recovered = Assert.Single(await store.ClaimAsync(OutboxProducer.Rooms, OutboxConsumer.CacheInvalidation, claimant1, owner1));
        Assert.NotEqual(firstLease.Token, recovered.Token);
        await Effect(connection, recovered.EventId);
        Assert.Equal(1L, await Scalar(connection, "SELECT count(*) FROM consumer_spike.effects"));
        Assert.False(await store.AcknowledgeAsync(firstLease, connection));
        Assert.True(await store.AcknowledgeAsync(recovered, connection));
        await new NpgsqlCommand($"UPDATE rooms.outbox_deliveries SET lease_until=clock_timestamp()+interval '1 second' WHERE event_id='{secondLease.EventId}'", connection).ExecuteNonQueryAsync();
        Assert.True(await store.RenewAsync(secondLease, connection));
        Assert.Equal(1L, await Scalar(connection, "SELECT count(*) FROM rooms.outbox_deliveries WHERE state='LEASED' AND lease_until>clock_timestamp()+interval '20 seconds'"));
        Assert.True(await store.FailAsync(secondLease, connection, DeliveryError.TEMPORARY_UNAVAILABLE));
        Assert.Equal(1L, await Scalar(connection, "SELECT count(*) FROM rooms.outbox_deliveries WHERE state='PENDING' AND attempts=1 AND next_attempt_at>clock_timestamp()"));
        await new NpgsqlCommand("UPDATE rooms.outbox_deliveries SET attempts=9,next_attempt_at=clock_timestamp()-interval '1 second' WHERE state='PENDING'", connection).ExecuteNonQueryAsync();
        var tenth = Assert.Single(await store.ClaimAsync(OutboxProducer.Rooms, OutboxConsumer.CacheInvalidation, claimant2, owner2));
        Assert.Equal(10, tenth.Attempts); Assert.True(await store.FailAsync(tenth, connection, DeliveryError.HANDLER_FAILURE));
        Assert.Equal(1L, await Scalar(connection, "SELECT count(*) FROM rooms.outbox_deliveries WHERE state='FAILED_REQUIRES_REVIEW'"));
        var abandoned = Event();
        await using (var transaction = await connection.BeginTransactionAsync())
        {
            await store.AppendAsync(OutboxProducer.Rooms, connection, transaction, abandoned with { Payload = new OutboxPayload(Projection: ProjectionName.Catalog, ProjectionVersion: 2) });
            await transaction.CommitAsync();
        }
        await new NpgsqlCommand($"UPDATE rooms.outbox_deliveries SET attempts=10,state='LEASED',lease_owner='{owner1}',lease_token='{Guid.NewGuid()}',lease_until=clock_timestamp()-interval '1 second' WHERE event_id='{abandoned.EventId}'", connection).ExecuteNonQueryAsync();
        Assert.Empty(await store.ClaimAsync(OutboxProducer.Rooms, OutboxConsumer.CacheInvalidation, claimant1, owner1));
        Assert.Equal(2L, await Scalar(connection, "SELECT count(*) FROM rooms.outbox_deliveries WHERE state='FAILED_REQUIRES_REVIEW'"));
        var workerEvent = Event();
        await using (var transaction = await connection.BeginTransactionAsync())
        {
            await store.AppendAsync(OutboxProducer.Rooms, connection, transaction, workerEvent with { Payload = new OutboxPayload(Projection: ProjectionName.Catalog, ProjectionVersion: 2) });
            await transaction.CommitAsync();
        }
        await using var source = NpgsqlDataSource.Create(connectionString);
        var handler = new SyntheticConsumer(source);
        using var worker = new OutboxWorker(source, store, [handler], NullLogger<OutboxWorker>.Instance);
        await worker.StartAsync(CancellationToken.None);
        try
        {
            await handler.Observed.Task.WaitAsync(TimeSpan.FromSeconds(15));
            for (var i = 0; i < 30 && await Scalar(connection, "SELECT count(*) FROM rooms.outbox_deliveries WHERE state='DELIVERED'") < 2; i++) await Task.Delay(100);
            Assert.Equal(2L, await Scalar(connection, "SELECT count(*) FROM rooms.outbox_deliveries WHERE state='DELIVERED'"));
        }
        finally { await worker.StopAsync(CancellationToken.None); }
    }

    private static OutboxEnvelope Event() => new(Guid.NewGuid(), OutboxEventType.PublicProjectionChanged,
        DateTimeOffset.UtcNow, Guid.NewGuid(), Guid.NewGuid(), new OutboxPayload(), []);
    private static async Task<long> Scalar(NpgsqlConnection connection, string sql) => (long)(await new NpgsqlCommand(sql, connection).ExecuteScalarAsync())!;
    private static async Task Expire(NpgsqlConnection connection, Guid id)
    {
        await using var command = new NpgsqlCommand("UPDATE rooms.outbox_deliveries SET lease_until=clock_timestamp()-interval '1 second' WHERE event_id=@id", connection);
        command.Parameters.AddWithValue("id", id); await command.ExecuteNonQueryAsync();
    }
    private static async Task Effect(NpgsqlConnection connection, Guid id)
    {
        await using var transaction = await connection.BeginTransactionAsync();
        await using var command = new NpgsqlCommand("WITH gate AS (INSERT INTO consumer_spike.dedupe(event_id) VALUES (@id) ON CONFLICT DO NOTHING RETURNING event_id) INSERT INTO consumer_spike.effects(event_id) SELECT event_id FROM gate", connection, transaction);
        command.Parameters.AddWithValue("id", id); await command.ExecuteNonQueryAsync(); await transaction.CommitAsync();
    }
    private sealed class SyntheticConsumer(NpgsqlDataSource source) : IOutboxConsumer
    {
        public OutboxConsumer Consumer => OutboxConsumer.CacheInvalidation;
        public TaskCompletionSource Observed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task ConsumeAsync(OutboxLease delivery, CancellationToken cancellationToken)
        {
            await using var connection = await source.OpenConnectionAsync(cancellationToken);
            await Effect(connection, delivery.EventId);
            Observed.TrySetResult();
        }
    }
}
