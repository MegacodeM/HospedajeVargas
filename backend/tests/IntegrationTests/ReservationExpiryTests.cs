using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Npgsql;
using Hv.Reservations.Application;
using Hv.Reservations.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Xunit;
namespace Hv.IntegrationTests;
public sealed partial class HttpsCsrfTests
{
    [Fact] public async Task ReservationExpiry_two_workers_expire_without_http_requests()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await IdentityMigrationTests.MigrateWithHostAsync(db);
        var password=Guid.NewGuid().ToString("N");await InitialAdministratorTests.RunBootstrap(db,password);
        await using var sql=new NpgsqlConnection(db);await sql.OpenAsync();
        async Task<object?> Scalar(string query){await using var cmd=new NpgsqlCommand(query,sql);return await cmd.ExecuteScalarAsync();}
        var actor=(Guid)(await Scalar("SELECT id FROM identity.users WHERE normalized_email='ADMIN@EXAMPLE.TEST'"))!;
        var type=Guid.NewGuid();var room=Guid.NewGuid();var reservation=Guid.NewGuid();var history=Guid.NewGuid();
        await Scalar($"""
            INSERT INTO rooms.room_types(id,name,normalized_name,description,capacity,active,version) VALUES('{type:D}','Demo','DEMO','Sintético',2,true,1);
            INSERT INTO rooms.rooms(id,number,normalized_number,type_id,capacity,active,published,occupancy,cleaning,version) VALUES('{room:D}','1','1','{type:D}',2,true,false,'LIBRE','LIMPIA',1);
            INSERT INTO website.policies VALUES('expiry-fixture',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp());
            INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('expiry-fixture',1,'Texto sintético','Condiciones sintéticas');
            INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
            VALUES('{reservation:D}','EXPIRY-TEST','{room:D}',NULL,'{actor:D}','PRESENCIAL','PENDIENTE',daterange(CURRENT_DATE+5,CURRENT_DATE+6,'[)'),1,100,'PEN','expiry-fixture',1,statement_timestamp()-interval '15 minutes',statement_timestamp(),1);
            INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) SELECT id,room_id,period,status FROM reservations.reservations WHERE id='{reservation:D}';
            INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at) VALUES('{history:D}','{reservation:D}',1,NULL,'PENDIENTE',clock_timestamp()-interval '15 minutes');
            """);
        using var rsa=RSA.Create(2048);var csr=new CertificateRequest("CN=localhost",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        using var cert=csr.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2),DateTimeOffset.UtcNow.AddHours(1));
        var dir=Directory.CreateTempSubdirectory("hv-expiry-");var pfx=Path.Combine(dir.FullName,"temporary.pfx");var ring=Directory.CreateDirectory(Path.Combine(dir.FullName,"keys")).FullName;
        System.Diagnostics.Process? first=null,second=null;
        try
        {
            await File.WriteAllBytesAsync(pfx,cert.Export(X509ContentType.Pfx,password));first=StartHost(FreePort(),pfx,password,ring,db);second=StartHost(FreePort(),pfx,password,ring,db);
            for(var i=0;i<100;i++)
            {
                if((string?)await Scalar($"SELECT status FROM reservations.reservations WHERE id='{reservation:D}'")=="EXPIRADA") break;
                await Task.Delay(200);
            }
            Assert.Equal("EXPIRADA",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{reservation:D}'"));
            Assert.Equal(false,await Scalar($"SELECT active FROM reservations.room_allocations WHERE reservation_id='{reservation:D}'"));
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM reservations.reservation_history WHERE reservation_id='{reservation:D}' AND to_status='EXPIRADA'"));
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM reservations.outbox_events WHERE resource_id='{reservation:D}' AND type='ReservationExpired'"));
            for(var i=0;i<100 && (long)(await Scalar($"SELECT count(*) FROM notifications.notifications WHERE resource_id='{reservation:D}' AND recipient_id='{actor:D}' AND kind='RESERVATION_EXPIRED'"))! == 0;i++) await Task.Delay(200);
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM notifications.notifications WHERE resource_id='{reservation:D}' AND recipient_id='{actor:D}' AND kind='RESERVATION_EXPIRED'"));
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM reporting.audit_entries WHERE resource_id='{reservation:D}' AND role='SYSTEM'"));
            await Assert.ThrowsAsync<PostgresException>(()=>Scalar($"UPDATE reservations.reservations SET status='PENDIENTE',version=version+1 WHERE id='{reservation:D}'"));
            Stop(second);second=null;Stop(first);first=null;
            var boundary=Guid.NewGuid();
            await Scalar($"""
                INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
                VALUES('{boundary:D}','BOUNDARY-TEST','{room:D}',NULL,'{actor:D}','PRESENCIAL','PENDIENTE',daterange(CURRENT_DATE+8,CURRENT_DATE+9,'[)'),1,100,'PEN','expiry-fixture',1,statement_timestamp()-interval '15 minutes',statement_timestamp(),1);
                INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) SELECT id,room_id,period,status FROM reservations.reservations WHERE id='{boundary:D}';
                INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at) VALUES(gen_random_uuid(),'{boundary:D}',1,NULL,'PENDIENTE',statement_timestamp()-interval '15 minutes');
                """);
            await using(var exactConnection=new NpgsqlConnection(db))
            {
                await exactConnection.OpenAsync();
                await using var context=new ReservationDb(new DbContextOptionsBuilder<ReservationDb>().UseNpgsql(exactConnection).Options);
                await using var transaction=await context.Database.BeginTransactionAsync();
                var store=new ExpiryStore(context);var pending=await store.LockPendingAsync(room,default);var row=Assert.Single(pending,x=>x.Id==boundary);
                await store.ExpireAsync(row,row.ExpiresAt,default);await transaction.CommitAsync();
            }
            Assert.Equal("EXPIRADA",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{boundary:D}'"));
        }
        finally{Stop(second);Stop(first);dir.Delete(true);}
    }
}
