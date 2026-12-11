using Hv.Billing.Infrastructure;
using Hv.Reservations.Infrastructure;
using Hv.Rooms.Infrastructure;
using Hv.Website.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Hv.IntegrationTests;

public sealed partial class HttpsCsrfTests
{
    [Fact]
    public async Task Stays_migrate_from_T12_without_replacing_existing_tables()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await MigrateT05Async(db);
        await using(var context=new InventoryDb(new DbContextOptionsBuilder<InventoryDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__inventory_migrations","rooms")).Options))await context.Database.MigrateAsync();
        await using(var context=new PricingDb(new DbContextOptionsBuilder<PricingDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__pricing_migrations","billing")).Options))await context.Database.MigrateAsync();
        await using(var context=new ContentDb(new DbContextOptionsBuilder<ContentDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__content_migrations","website")).Options))await context.Database.MigrateAsync();
        await using(var context=new ReservationDb(new DbContextOptionsBuilder<ReservationDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__reservation_migrations","reservations")).Options))
            await context.GetService<IMigrator>().MigrateAsync("20261211000500_ReservationCore");
        await using(var context=new PaymentDb(new DbContextOptionsBuilder<PaymentDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__payment_migrations","billing")).Options))await context.Database.MigrateAsync();
        await using var sql=new NpgsqlConnection(db);await sql.OpenAsync();
        async Task<object?> Scalar(string query){await using var cmd=new NpgsqlCommand(query,sql);return await cmd.ExecuteScalarAsync();}
        var actor=Guid.NewGuid();var type=Guid.NewGuid();var room=Guid.NewGuid();var reservation=Guid.NewGuid();var email=$"{actor:N}@example.test";
        await Scalar($"""
            INSERT INTO identity.users(id,name,active,role_version,version,created_at,user_name,normalized_user_name,email,normalized_email,email_confirmed,password_hash,security_stamp,concurrency_stamp,phone_number_confirmed,two_factor_enabled,lockout_enabled,access_failed_count)
            VALUES('{actor:D}','Sintético',true,1,1,clock_timestamp(),'{email}','{email.ToUpperInvariant()}','{email}','{email.ToUpperInvariant()}',false,'fixture-only','fixture','fixture',false,false,false,0);
            INSERT INTO rooms.room_types(id,name,normalized_name,description,capacity,active,version) VALUES('{type:D}','Migración','MIGRACION','Sintético',2,true,1);
            INSERT INTO rooms.rooms(id,number,normalized_number,type_id,capacity,active,published,occupancy,cleaning,version) VALUES('{room:D}','M1','M1','{type:D}',2,true,false,'LIBRE','LIMPIA',1);
            INSERT INTO website.policies VALUES('migrate-stay',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp());
            INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('migrate-stay',1,'Sintético','Sintético');
            INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
            SELECT '{reservation:D}','{reservation:N}','{room:D}','{actor:D}','{actor:D}','WEB','PENDIENTE',daterange(current_date+3,current_date+4,'[)'),1,123.45,'PEN','migrate-stay',1,t,t+interval '15 minutes',1 FROM (SELECT clock_timestamp() AS t) q;
            INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) SELECT id,room_id,period,status FROM reservations.reservations WHERE id='{reservation:D}';
            """);
        var oldReservation=await Scalar("SELECT 'reservations.reservations'::regclass::oid");
        var oldPayment=await Scalar("SELECT 'billing.payment_reversals'::regclass::oid");
        Assert.Equal(true,await Scalar("SELECT to_regclass('reservations.stays') IS NULL"));
        await IdentityMigrationTests.MigrateWithHostAsync(db);
        Assert.Equal(oldReservation,await Scalar("SELECT 'reservations.reservations'::regclass::oid"));
        Assert.Equal(oldPayment,await Scalar("SELECT 'billing.payment_reversals'::regclass::oid"));
        Assert.Equal(123.45m,await Scalar($"SELECT total FROM reservations.reservations WHERE id='{reservation:D}'"));
        Assert.Equal(true,await Scalar($"SELECT active FROM reservations.room_allocations WHERE reservation_id='{reservation:D}'"));
        Assert.Equal(1L,await Scalar("SELECT count(*) FROM reservations.__reservation_migrations WHERE \"MigrationId\"='20261212000800_Stays'"));
        Assert.Equal(1L,await Scalar("SELECT count(*) FROM rooms.__cleaning_task_migrations WHERE \"MigrationId\"='20261212000900_InitialCleaningTasks'"));
    }
}
