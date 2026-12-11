using Hv.Billing.Infrastructure;
using Hv.Rooms.Infrastructure;
using Hv.Website.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;
namespace Hv.IntegrationTests;
public sealed partial class HttpsCsrfTests
{
    [Fact] public async Task ReservationMigration_upgrades_T09_without_replacing_outbox()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await MigrateT05Async(db);
        await using(var inventory=new InventoryDb(new DbContextOptionsBuilder<InventoryDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__inventory_migrations","rooms")).Options))await inventory.Database.MigrateAsync();
        await using(var pricing=new PricingDb(new DbContextOptionsBuilder<PricingDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__pricing_migrations","billing")).Options))await pricing.Database.MigrateAsync();
        await using(var website=new ContentDb(new DbContextOptionsBuilder<ContentDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__content_migrations","website")).Options))await website.Database.MigrateAsync();
        await using var sql=new NpgsqlConnection(db);await sql.OpenAsync();
        async Task<object?> Scalar(string query){await using var cmd=new NpgsqlCommand(query,sql);return await cmd.ExecuteScalarAsync();}
        var old=await Scalar("SELECT 'reservations.outbox_events'::regclass::oid");var eventId=Guid.NewGuid();
        await Scalar($"INSERT INTO reservations.outbox_events(id,type,schema_version,occurred_at,resource_id,correlation_id,payload,recipient_ids) VALUES('{eventId:D}','ReservationExpired',1,clock_timestamp(),gen_random_uuid(),'{Guid.NewGuid():D}','{{}}'::jsonb,ARRAY[]::uuid[])");
        await IdentityMigrationTests.MigrateWithHostAsync(db);
        Assert.Equal(old,await Scalar("SELECT 'reservations.outbox_events'::regclass::oid"));
        Assert.Equal(1L,await Scalar($"SELECT count(*) FROM reservations.outbox_events WHERE id='{eventId:D}'"));
        Assert.Equal(5L,await Scalar("SELECT count(*) FROM pg_tables WHERE schemaname='reservations' AND tablename IN ('reservations','room_allocations','guest_contacts','price_nights','reservation_history')"));
        Assert.Equal(1L,await Scalar("SELECT count(*) FROM pg_constraint WHERE conname='ex_room_allocation'"));
    }
}
