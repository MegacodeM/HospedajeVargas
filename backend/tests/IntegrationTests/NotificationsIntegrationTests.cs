using Hv.BuildingBlocks.Events;
using Hv.Identity.Domain;
using Hv.Identity.Infrastructure;
using Hv.Notifications.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Hv.IntegrationTests;

public class NotificationsIntegrationTests
{
    [Fact]
    public async Task Consumer_commit_before_ack_is_deduplicated_and_inbox_is_private()
    {
        await using var postgres = new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(create => { foreach (var bindings in create.HostConfig.PortBindings.Values) foreach (var binding in bindings) binding.HostIP = "127.0.0.1"; }).Build();
        await postgres.StartAsync();
        var cs = postgres.GetConnectionString();
        await IdentityMigrationTests.MigrateWithHostAsync(cs);
        await using var source = NpgsqlDataSource.Create(cs);
        await using var db = new IdentityDbContext(new DbContextOptionsBuilder<IdentityDbContext>().UseNpgsql(cs).Options);
        var user = CreateUser(); var other = CreateUser();
        db.Users.AddRange(user, other); await db.SaveChangesAsync();
        var store = new NotificationsStore(source);
        var outbox = new OutboxStore();
        var envelope = new OutboxEnvelope(Guid.NewGuid(), OutboxEventType.CleaningAssigned, DateTimeOffset.UtcNow,
            Guid.NewGuid(), Guid.NewGuid(), new OutboxPayload(RoomId: Guid.NewGuid(), AssigneeId: user.Id), [user.Id]);
        await using var connection = await source.OpenConnectionAsync();
        await using (var tx = await connection.BeginTransactionAsync())
        { await outbox.AppendAsync(OutboxProducer.Rooms, connection, tx, envelope); await tx.CommitAsync(); }
        var first = Assert.Single(await outbox.ClaimAsync(OutboxProducer.Rooms, OutboxConsumer.Notifications, connection, Guid.NewGuid().ToString()));
        await store.ConsumeAsync(first.EventId, first.ResourceId, "CLEANING_ASSIGNED", "Tarea de limpieza asignada", first.RecipientIds, default);
        await using (var expire = new NpgsqlCommand("UPDATE rooms.outbox_deliveries SET lease_until=clock_timestamp()-interval '1 second' WHERE event_id=@id", connection))
        { expire.Parameters.AddWithValue("id", first.EventId); await expire.ExecuteNonQueryAsync(); }
        Assert.False(await outbox.AcknowledgeAsync(first, connection));
        var recovered = Assert.Single(await outbox.ClaimAsync(OutboxProducer.Rooms, OutboxConsumer.Notifications, connection, Guid.NewGuid().ToString()));
        await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => store.ConsumeAsync(recovered.EventId, recovered.ResourceId, "CLEANING_ASSIGNED", "Tarea de limpieza asignada", recovered.RecipientIds, default)));
        Assert.True(await outbox.AcknowledgeAsync(recovered, connection));
        var page = await store.ListOwnAsync(user.Id, 1, 20, true, default);
        var notification = Assert.Single(page.Items);
        Assert.Equal(1, page.Total); Assert.Null(notification.ReadAt);
        Assert.Empty((await store.ListOwnAsync(other.Id, 1, 20, null, default)).Items);
        Assert.Null(await store.MarkOwnReadAsync(other.Id, notification.Id, default));
        var marked = await store.MarkOwnReadAsync(user.Id, notification.Id, default);
        Assert.NotNull(marked?.ReadAt);
        Assert.Equal(marked!.ReadAt, (await store.MarkOwnReadAsync(user.Id, notification.Id, default))!.ReadAt);
        Assert.Empty((await store.ListOwnAsync(user.Id, 1, 20, true, default)).Items);
        Assert.Equal(1L, await new NpgsqlCommand("SELECT count(*) FROM notifications.notifications", connection).ExecuteScalarAsync());
        Assert.Equal(1L, await new NpgsqlCommand("SELECT count(*) FROM notifications.consumed_events", connection).ExecuteScalarAsync());
        var failedEvent = Guid.NewGuid();
        await new NpgsqlCommand("CREATE FUNCTION notifications.fail_test() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'synthetic failure'; END $$; CREATE TRIGGER fail_test AFTER INSERT ON notifications.notifications FOR EACH ROW EXECUTE FUNCTION notifications.fail_test()", connection).ExecuteNonQueryAsync();
        await Assert.ThrowsAsync<PostgresException>(() => store.ConsumeAsync(failedEvent, Guid.NewGuid(), "CLEANING_ASSIGNED", "Tarea de limpieza asignada", [user.Id], default));
        await using (var check = new NpgsqlCommand("SELECT count(*) FROM notifications.consumed_events WHERE event_id=@event", connection))
        { check.Parameters.AddWithValue("event", failedEvent); Assert.Equal(0L, await check.ExecuteScalarAsync()); }
        await new NpgsqlCommand("DROP TRIGGER fail_test ON notifications.notifications; DROP FUNCTION notifications.fail_test()", connection).ExecuteNonQueryAsync();
        await store.ConsumeAsync(failedEvent, Guid.NewGuid(), "CLEANING_ASSIGNED", "Tarea de limpieza asignada", [user.Id], default);
        await using (var check = new NpgsqlCommand("SELECT count(*) FROM notifications.notifications WHERE event_id=@event", connection))
        { check.Parameters.AddWithValue("event", failedEvent); Assert.Equal(1L, await check.ExecuteScalarAsync()); }
        var nobody = Guid.NewGuid();
        await store.ConsumeAsync(nobody, Guid.NewGuid(), "CRITICAL_INCIDENT_OPENED", "Incidencia crítica registrada", [], default);
        await using (var check = new NpgsqlCommand("SELECT outcome FROM notifications.consumed_events WHERE event_id=@event", connection))
        { check.Parameters.AddWithValue("event", nobody); Assert.Equal("NO_ELIGIBLE_RECIPIENT", await check.ExecuteScalarAsync()); }
    }
    private static HvUser CreateUser()
    {
        var id = Guid.NewGuid(); var email = $"{id:N}@example.test";
        var user = new HvUser { Id = id, Name = "Prueba sintética", UserName = email, NormalizedUserName = email.ToUpperInvariant(), Email = email,
            NormalizedEmail = email.ToUpperInvariant(), CreatedAt = DateTimeOffset.UtcNow, SecurityStamp = Guid.NewGuid().ToString(), ConcurrencyStamp = Guid.NewGuid().ToString() };
        user.PasswordHash = new PasswordHasher<HvUser>().HashPassword(user, $"Hv-{Guid.NewGuid():N}Aa9!");
        return user;
    }
}
