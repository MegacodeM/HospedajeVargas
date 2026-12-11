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
    [Fact] public async Task ReversalMigration_preserves_T11_payment_table()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await MigrateT05Async(db);
        await using(var c=new InventoryDb(new DbContextOptionsBuilder<InventoryDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__inventory_migrations","rooms")).Options))await c.Database.MigrateAsync();
        await using(var c=new PricingDb(new DbContextOptionsBuilder<PricingDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__pricing_migrations","billing")).Options))await c.Database.MigrateAsync();
        await using(var c=new ContentDb(new DbContextOptionsBuilder<ContentDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__content_migrations","website")).Options))await c.Database.MigrateAsync();
        await using(var c=new ReservationDb(new DbContextOptionsBuilder<ReservationDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__reservation_migrations","reservations")).Options))await c.Database.MigrateAsync();
        await using(var c=new PaymentDb(new DbContextOptionsBuilder<PaymentDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__payment_migrations","billing")).Options))
            await c.GetService<IMigrator>().MigrateAsync("20261211000600_SimulatedPayments");
        await using var sql=new NpgsqlConnection(db);await sql.OpenAsync();
        async Task<object?> Scalar(string text){await using var cmd=new NpgsqlCommand(text,sql);return await cmd.ExecuteScalarAsync();}
        var previous=await Scalar("SELECT 'billing.payment_attempts'::regclass::oid");
        await InitialAdministratorTests.RunBootstrap(db,Guid.NewGuid().ToString("N"));
        var actor=(Guid)(await Scalar("SELECT id FROM identity.users WHERE normalized_email='ADMIN@EXAMPLE.TEST'"))!;var type=Guid.NewGuid();var room=Guid.NewGuid();var reservation=Guid.NewGuid();var payment=Guid.NewGuid();
        await Scalar($"""
            INSERT INTO rooms.room_types(id,name,normalized_name,description,capacity,active,version) VALUES('{type:D}','Migración','MIGRACION','Sintético',2,true,1);
            INSERT INTO rooms.rooms(id,number,normalized_number,type_id,capacity,active,published,occupancy,cleaning,version) VALUES('{room:D}','M','M','{type:D}',2,true,false,'LIBRE','LIMPIA',1);
            INSERT INTO website.policies VALUES('migration-fixture',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp());
            INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('migration-fixture',1,'Sintético','Sintético');
            INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
            VALUES('{reservation:D}','MIGRATION','{room:D}',NULL,'{actor:D}','PRESENCIAL','PENDIENTE',daterange(CURRENT_DATE+4,CURRENT_DATE+5,'[)'),1,123.45,'PEN','migration-fixture',1,statement_timestamp(),statement_timestamp()+interval '15 minutes',1);
            INSERT INTO billing.payment_attempts(id,reservation_id,amount,currency,status,scenario,recorded_at,recorded_by) VALUES('{payment:D}','{reservation:D}',123.45,'PEN','APROBADO','STANDARD_DEMO',clock_timestamp(),'{actor:D}');
            UPDATE reservations.reservations SET status='CONFIRMADA',version=2 WHERE id='{reservation:D}';
            """);
        Assert.Equal(true,await Scalar("SELECT to_regclass('billing.payment_reversals') IS NULL"));
        await IdentityMigrationTests.MigrateWithHostAsync(db);
        Assert.Equal(previous,await Scalar("SELECT 'billing.payment_attempts'::regclass::oid"));
        Assert.Equal(1L,await Scalar($"SELECT count(*) FROM billing.payment_attempts WHERE id='{payment:D}' AND amount=123.45 AND status='APROBADO'"));
        Assert.Equal(1L,await Scalar("SELECT count(*) FROM billing.__payment_migrations WHERE \"MigrationId\"='20261211000700_PaymentReversals'"));
        Assert.Equal(2L,await Scalar("SELECT count(*) FROM pg_constraint WHERE conrelid='billing.payment_reversals'::regclass AND contype='u'"));
    }
}
