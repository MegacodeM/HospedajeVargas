using Hv.Billing.Infrastructure;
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
    [Fact] public async Task PaymentMigration_upgrades_T10_and_preserves_existing_tables()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await MigrateT05Async(db);
        await using(var context=new InventoryDb(new DbContextOptionsBuilder<InventoryDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__inventory_migrations","rooms")).Options))await context.Database.MigrateAsync();
        await using(var context=new PricingDb(new DbContextOptionsBuilder<PricingDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__pricing_migrations","billing")).Options))await context.Database.MigrateAsync();
        await using(var context=new ContentDb(new DbContextOptionsBuilder<ContentDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__content_migrations","website")).Options))await context.Database.MigrateAsync();
        await using(var context=new ReservationDb(new DbContextOptionsBuilder<ReservationDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__reservation_migrations","reservations")).Options))await context.Database.MigrateAsync();
        await using var sql=new NpgsqlConnection(db);await sql.OpenAsync();
        async Task<object?> Scalar(string query){await using var command=new NpgsqlCommand(query,sql);return await command.ExecuteScalarAsync();}
        var reservationTable=await Scalar("SELECT 'reservations.reservations'::regclass::oid");var outboxTable=await Scalar("SELECT 'reservations.outbox_events'::regclass::oid");
        Assert.Equal(true,await Scalar("SELECT to_regclass('billing.payment_attempts') IS NULL"));
        await IdentityMigrationTests.MigrateWithHostAsync(db);
        Assert.Equal(reservationTable,await Scalar("SELECT 'reservations.reservations'::regclass::oid"));
        Assert.Equal(outboxTable,await Scalar("SELECT 'reservations.outbox_events'::regclass::oid"));
        Assert.Equal(1L,await Scalar("SELECT count(*) FROM pg_indexes WHERE schemaname='billing' AND indexname='ux_payment_approved'"));
        Assert.Equal(1L,await Scalar("SELECT count(*) FROM billing.__payment_migrations WHERE \"MigrationId\"='20261211000600_SimulatedPayments'"));
    }
}
