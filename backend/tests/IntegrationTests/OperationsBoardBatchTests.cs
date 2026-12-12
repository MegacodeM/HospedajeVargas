using System.Data.Common;
using HospedajeVargas.Api.Orchestration;
using Hv.Reservations.Infrastructure;
using Hv.Rooms.Infrastructure;
using Hv.Website.Infrastructure;
using Hv.Website.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Hv.IntegrationTests;
public sealed class OperationsBoardBatchTests
{
    private sealed class Counter : DbCommandInterceptor
    {
        public int Count {get;set;}
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,CommandEventData eventData,InterceptionResult<DbDataReader> result,CancellationToken cancellationToken=default)
        {Count++;return base.ReaderExecutingAsync(command,eventData,result,cancellationToken);}
        public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command,CommandEventData eventData,InterceptionResult<object> result,CancellationToken cancellationToken=default)
        {Count++;return base.ScalarExecutingAsync(command,eventData,result,cancellationToken);}
    }
    [Fact]
    public async Task Board_uses_a_fixed_number_of_queries_for_one_or_many_rooms()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await IdentityMigrationTests.MigrateWithHostAsync(db);
        await using var connection=new NpgsqlConnection(db);await connection.OpenAsync();var type=Guid.NewGuid();var actor=Guid.NewGuid();var email=$"{actor:N}@example.test";
        await using(var seed=new NpgsqlCommand($"""
            INSERT INTO identity.users(id,name,active,role_version,version,created_at,user_name,normalized_user_name,email,normalized_email,email_confirmed,password_hash,security_stamp,concurrency_stamp,phone_number_confirmed,two_factor_enabled,lockout_enabled,access_failed_count)
            VALUES('{actor:D}','Sintético',true,1,1,clock_timestamp(),'{email}','{email.ToUpperInvariant()}','{email}','{email.ToUpperInvariant()}',false,'fixture-only','fixture','fixture',false,false,false,0);
            INSERT INTO identity.user_roles(user_id,role_id) SELECT '{actor:D}',id FROM identity.roles WHERE name='ADMIN';
            INSERT INTO website.policies VALUES('batch-policy',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp());
            INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('batch-policy',1,'Sintético','Sintético');
            INSERT INTO rooms.room_types(id,name,normalized_name,description,capacity,active,version) VALUES('{type:D}','Lote','LOTE','Sintético',2,true,1);
            INSERT INTO rooms.rooms(id,number,normalized_number,type_id,capacity,active,published,occupancy,cleaning,version) VALUES(gen_random_uuid(),'R01','R01','{type:D}',2,true,false,'LIBRE','LIMPIA',1);
            """,connection))await seed.ExecuteNonQueryAsync();
        async Task SeedStays()
        {
            await using var seed=new NpgsqlCommand($"""
                INSERT INTO website.policies(version,check_in_from,check_out_by,hold_minutes,cancellation_rule,active,created_at)
                SELECT 'batch-'||r.number,TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',false,clock_timestamp()-interval '3 days'
                FROM rooms.rooms r WHERE NOT EXISTS(SELECT FROM website.policies p WHERE p.version='batch-'||r.number);
                INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text)
                SELECT p.version,1,'Sintético','Sintético' FROM website.policies p WHERE p.version LIKE 'batch-R%' AND NOT EXISTS(SELECT FROM website.policy_texts t WHERE t.policy_version=p.version);
                INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
                SELECT gen_random_uuid(),'B-'||r.number,r.id,NULL,'{actor:D}','PRESENCIAL','PENDIENTE',daterange((clock_timestamp() AT TIME ZONE 'America/Lima')::date-1,(clock_timestamp() AT TIME ZONE 'America/Lima')::date,'[)'),1,100,'PEN','batch-'||r.number,1,t,t+interval '15 minutes',1
                FROM rooms.rooms r CROSS JOIN (SELECT clock_timestamp()-interval '2 days' AS t) q WHERE NOT EXISTS(SELECT FROM reservations.reservations x WHERE x.room_id=r.id);
                INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) SELECT id,room_id,period,status FROM reservations.reservations WHERE status='PENDIENTE';
                INSERT INTO billing.payment_attempts(id,reservation_id,amount,currency,status,scenario,recorded_at,recorded_by)
                SELECT gen_random_uuid(),id,total,currency,'APROBADO','STANDARD_DEMO',created_at+interval '1 minute','{actor:D}' FROM reservations.reservations WHERE status='PENDIENTE';
                UPDATE reservations.reservations SET status='CONFIRMADA',version=version+1 WHERE status='PENDIENTE';
                UPDATE reservations.reservations SET status='CHECK_IN',version=version+1 WHERE status='CONFIRMADA';
                INSERT INTO reservations.stays(id,reservation_id,room_id,checked_in_at,checked_in_by)
                SELECT gen_random_uuid(),r.id,r.room_id,clock_timestamp()-interval '1 day','{actor:D}' FROM reservations.reservations r WHERE r.status='CHECK_IN' AND NOT EXISTS(SELECT FROM reservations.stays s WHERE s.reservation_id=r.id);
                UPDATE rooms.rooms SET occupancy='OCUPADA',version=version+1 WHERE occupancy='LIBRE';
                """,connection);await seed.ExecuteNonQueryAsync();
        }
        await SeedStays();
        var counter=new Counter();
        await using var inventory=new InventoryDb(new DbContextOptionsBuilder<InventoryDb>().UseNpgsql(connection).AddInterceptors(counter).Options);
        await using var cleaning=new CleaningTaskDb(new DbContextOptionsBuilder<CleaningTaskDb>().UseNpgsql(connection).AddInterceptors(counter).Options);
        await using var reservations=new ReservationDb(new DbContextOptionsBuilder<ReservationDb>().UseNpgsql(connection).AddInterceptors(counter).Options);
        await using var content=new ContentDb(new DbContextOptionsBuilder<ContentDb>().UseNpgsql(connection).AddInterceptors(counter).Options);
        var board=new OperationsBoardCoordinator(connection,[inventory,cleaning,reservations,content],new OperationsBoardRooms(inventory,cleaning),new OperationsBoardReservations(reservations),new WebsiteFacade(new ContentStore(content),null!,null!));
        var single=await board.GetAsync(null,1,50,CancellationToken.None);Assert.Single(single.Rooms);var queryCount=counter.Count;
        await using(var seed=new NpgsqlCommand($"""
            INSERT INTO rooms.rooms(id,number,normalized_number,type_id,capacity,active,published,occupancy,cleaning,version)
            SELECT gen_random_uuid(),'R'||lpad(n::text,2,'0'),'R'||lpad(n::text,2,'0'),'{type:D}',2,true,false,'LIBRE','LIMPIA',1 FROM generate_series(2,40) n;
            """,connection))await seed.ExecuteNonQueryAsync();
        await SeedStays();
        counter.Count=0;var many=await board.GetAsync(null,1,50,CancellationToken.None);
        Assert.Equal(40,many.Rooms.Count);Assert.True(queryCount>0);Assert.Equal(queryCount,counter.Count);
    }
}
