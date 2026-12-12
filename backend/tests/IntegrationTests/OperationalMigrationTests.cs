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
    public async Task Operational_migrations_upgrade_T14_without_replacing_tasks()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await MigrateT05Async(db);
        await using(var c=new InventoryDb(new DbContextOptionsBuilder<InventoryDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__inventory_migrations","rooms")).Options))await c.GetService<IMigrator>().MigrateAsync("20261211000400_RoomCatalog");
        await using(var c=new PricingDb(new DbContextOptionsBuilder<PricingDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__pricing_migrations","billing")).Options))await c.Database.MigrateAsync();
        await using(var c=new ContentDb(new DbContextOptionsBuilder<ContentDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__content_migrations","website")).Options))await c.Database.MigrateAsync();
        await using(var c=new ReservationDb(new DbContextOptionsBuilder<ReservationDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__reservation_migrations","reservations")).Options))await c.Database.MigrateAsync();
        await using(var c=new CleaningTaskDb(new DbContextOptionsBuilder<CleaningTaskDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__cleaning_task_migrations","rooms")).Options))await c.GetService<IMigrator>().MigrateAsync("20261212001000_CleaningExecution");
        await using(var c=new PaymentDb(new DbContextOptionsBuilder<PaymentDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__payment_migrations","billing")).Options))await c.Database.MigrateAsync();
        await using var sql=new NpgsqlConnection(db);await sql.OpenAsync();
        async Task<object?> Scalar(string query){await using var cmd=new NpgsqlCommand(query,sql);return await cmd.ExecuteScalarAsync();}
        var actor=Guid.NewGuid();var type=Guid.NewGuid();var room=Guid.NewGuid();var reservation=Guid.NewGuid();var stay=Guid.NewGuid();var task=Guid.NewGuid();var email=$"{actor:N}@example.test";
        await Scalar($"""
            INSERT INTO identity.users(id,name,active,role_version,version,created_at,user_name,normalized_user_name,email,normalized_email,email_confirmed,password_hash,security_stamp,concurrency_stamp,phone_number_confirmed,two_factor_enabled,lockout_enabled,access_failed_count)
            VALUES('{actor:D}','Sintético',true,1,1,clock_timestamp(),'{email}','{email.ToUpperInvariant()}','{email}','{email.ToUpperInvariant()}',false,'fixture-only','fixture','fixture',false,false,false,0);
            INSERT INTO rooms.room_types(id,name,normalized_name,description,capacity,active,version) VALUES('{type:D}','Migración','MIGRACION','Sintético',2,true,1);
            INSERT INTO rooms.rooms(id,number,normalized_number,type_id,capacity,active,published,occupancy,cleaning,version) VALUES('{room:D}','M1','M1','{type:D}',2,true,false,'LIBRE','PENDIENTE',1);
            INSERT INTO website.policies VALUES('operations-migrate',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp());
            INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('operations-migrate',1,'Sintético','Sintético');
            INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
            SELECT '{reservation:D}','{reservation:N}','{room:D}','{actor:D}','{actor:D}','WEB','PENDIENTE',daterange(current_date-2,current_date-1,'[)'),1,123.45,'PEN','operations-migrate',1,t,t+interval '15 minutes',1 FROM (SELECT clock_timestamp() AS t) q;
            UPDATE reservations.reservations SET status='CONFIRMADA',version=version+1 WHERE id='{reservation:D}';
            UPDATE reservations.reservations SET status='CHECK_IN',version=version+1 WHERE id='{reservation:D}';
            INSERT INTO reservations.stays(id,reservation_id,room_id,checked_in_at,checked_in_by) VALUES('{stay:D}','{reservation:D}','{room:D}',clock_timestamp()-interval '1 day','{actor:D}');
            UPDATE reservations.stays SET checked_out_at=clock_timestamp(),checked_out_by='{actor:D}' WHERE id='{stay:D}';
            UPDATE reservations.reservations SET status='FINALIZADA',version=version+1 WHERE id='{reservation:D}';
            INSERT INTO rooms.cleaning_tasks(id,stay_id,room_id,status,created_at,version) VALUES('{task:D}','{stay:D}','{room:D}','PENDIENTE',clock_timestamp(),1);
            """);
        var before=await Scalar("SELECT 'rooms.cleaning_tasks'::regclass::oid");
        await IdentityMigrationTests.MigrateWithHostAsync(db);
        Assert.Equal(before,await Scalar("SELECT 'rooms.cleaning_tasks'::regclass::oid"));
        Assert.Equal(1L,await Scalar($"SELECT count(*) FROM rooms.cleaning_tasks WHERE id='{task:D}' AND status='PENDIENTE' AND version=1"));
        Assert.Equal(1L,await Scalar("SELECT count(*) FROM rooms.__inventory_migrations WHERE \"MigrationId\"='20261212001100_OperationalBlocks'"));
        Assert.Equal(1L,await Scalar("SELECT count(*) FROM rooms.__cleaning_task_migrations WHERE \"MigrationId\"='20261212001200_IncidentTaskReference'"));
    }
}
