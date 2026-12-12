using Hv.Billing.Infrastructure;
using Hv.BuildingBlocks.Events;
using Hv.Reservations.Infrastructure;
using Hv.Rooms.Infrastructure;
using Hv.Website.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Hv.IntegrationTests;
public sealed partial class HttpsCsrfTests
{
    [Fact]
    public async Task Notifications_migrates_previous_release_without_losing_outbox()
    {
        await using var pg = new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c => { foreach (var ports in c.HostConfig.PortBindings.Values) foreach (var p in ports) p.HostIP="127.0.0.1"; }).Build();
        await pg.StartAsync(); var db=pg.GetConnectionString(); await MigrateT05Async(db);
        await using (var c=new InventoryDb(new DbContextOptionsBuilder<InventoryDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__inventory_migrations","rooms")).Options)) await c.Database.MigrateAsync();
        await using (var c=new PricingDb(new DbContextOptionsBuilder<PricingDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__pricing_migrations","billing")).Options)) await c.Database.MigrateAsync();
        await using (var c=new ContentDb(new DbContextOptionsBuilder<ContentDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__content_migrations","website")).Options)) await c.Database.MigrateAsync();
        await using (var c=new ReservationDb(new DbContextOptionsBuilder<ReservationDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__reservation_migrations","reservations")).Options)) await c.Database.MigrateAsync();
        await using (var c=new CleaningTaskDb(new DbContextOptionsBuilder<CleaningTaskDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__cleaning_task_migrations","rooms")).Options)) await c.Database.MigrateAsync();
        await using (var c=new PaymentDb(new DbContextOptionsBuilder<PaymentDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__payment_migrations","billing")).Options)) await c.Database.MigrateAsync();
        await using var sql=new NpgsqlConnection(db); await sql.OpenAsync();
        var id=Guid.NewGuid();
        await using (var tx=await sql.BeginTransactionAsync())
        { await new OutboxStore().AppendAsync(OutboxProducer.Reservations,sql,tx,new(id,OutboxEventType.ReservationExpired,DateTimeOffset.UtcNow,Guid.NewGuid(),Guid.NewGuid(),new(),[])); await tx.CommitAsync(); }
        var oid=await new NpgsqlCommand("SELECT 'reservations.outbox_events'::regclass::oid",sql).ExecuteScalarAsync();
        await IdentityMigrationTests.MigrateWithHostAsync(db);
        Assert.Equal(oid,await new NpgsqlCommand("SELECT 'reservations.outbox_events'::regclass::oid",sql).ExecuteScalarAsync());
        await using var check=new NpgsqlCommand("SELECT count(*) FROM reservations.outbox_events WHERE id=@id",sql); check.Parameters.AddWithValue("id",id);
        Assert.Equal(1L,await check.ExecuteScalarAsync());
        Assert.Equal(1L,await new NpgsqlCommand("SELECT count(*) FROM notifications.\"__notifications_migrations\" WHERE \"MigrationId\"='20261212001300_Notifications'",sql).ExecuteScalarAsync());
    }
}
