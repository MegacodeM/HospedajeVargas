using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;
namespace Hv.IntegrationTests;
public sealed class ReservationIntegrityTests
{
    [Fact] public async Task Database_prevents_overlaps_under_concurrent_connections()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await IdentityMigrationTests.MigrateWithHostAsync(db);
        var password=Guid.NewGuid().ToString("N");await InitialAdministratorTests.RunBootstrap(db,password);
        await using var connection=new NpgsqlConnection(db);await connection.OpenAsync();
        async Task<object?> Scalar(string text){await using var cmd=new NpgsqlCommand(text,connection);return await cmd.ExecuteScalarAsync();}
        var actor=(Guid)(await Scalar("SELECT id FROM identity.users WHERE normalized_email='ADMIN@EXAMPLE.TEST'"))!;
        var type=Guid.NewGuid();var room=Guid.NewGuid();
        await Scalar($"INSERT INTO rooms.room_types(id,name,normalized_name,description,capacity,active,version) VALUES('{type:D}','Prueba','PRUEBA','Sintético',2,true,1); INSERT INTO rooms.rooms(id,number,normalized_number,type_id,capacity,active,published,occupancy,cleaning,version) VALUES('{room:D}','A','A','{type:D}',2,true,false,'LIBRE','LIMPIA',1)");
        await Scalar("INSERT INTO website.policies VALUES ('integrity-fixture',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp()); INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES ('integrity-fixture',1,'Texto sintético','Condiciones sintéticas')");
        async Task<bool> Attempt(DateOnly day)
        {
            await using var c=new NpgsqlConnection(db);await c.OpenAsync();await using var tx=await c.BeginTransactionAsync();var id=Guid.NewGuid();
            try
            {
                await using var cmd=new NpgsqlCommand("""
                    SELECT id FROM rooms.room_types WHERE id=@type FOR UPDATE;
                    SELECT id FROM rooms.rooms WHERE id=@room FOR UPDATE;
                    INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
                    VALUES(@id,@code,@room,NULL,@actor,'PRESENCIAL','PENDIENTE',daterange(@arrival,@departure,'[)'),2,100.00,'PEN','integrity-fixture',1,statement_timestamp(),statement_timestamp()+interval '15 minutes',1);
                    INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) VALUES(@id,@room,daterange(@arrival,@departure,'[)'),'PENDIENTE');
                    """,c,tx);
                cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("code",id.ToString("N"));cmd.Parameters.AddWithValue("room",room);cmd.Parameters.AddWithValue("actor",actor);
                cmd.Parameters.AddWithValue("type",type);
                cmd.Parameters.AddWithValue("arrival",day);cmd.Parameters.AddWithValue("departure",day.AddDays(2));
                await cmd.ExecuteNonQueryAsync();await tx.CommitAsync();return true;
            }
            catch(PostgresException e) when(e.SqlState=="23P01") {await tx.RollbackAsync();return false;}
        }
        var start=DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);
        for(var round=0;round<10;round++) Assert.Single(await Task.WhenAll(Attempt(start.AddDays(round*3)),Attempt(start.AddDays(round*3))),x=>x);
        Assert.Single(await Task.WhenAll(Enumerable.Range(0,20).Select(_=>Attempt(start.AddDays(40)))),x=>x);
        Assert.True(await Attempt(start.AddDays(42))); // Adjacent to the interval in the 20-request round.
        Assert.Equal(0L,await Scalar("SELECT count(*) FROM reservations.room_allocations a JOIN reservations.room_allocations b ON a.room_id=b.room_id AND a.reservation_id<b.reservation_id AND a.active AND b.active AND a.period && b.period"));
        Assert.Equal(12L,await Scalar("SELECT count(*) FROM reservations.room_allocations WHERE active"));
    }
}
