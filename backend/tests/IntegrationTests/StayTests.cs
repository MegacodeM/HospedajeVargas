using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Hv.Reservations.Application;
using Hv.Reservations.Infrastructure;
using Hv.Rooms.Infrastructure;
using HospedajeVargas.Api.Orchestration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Hv.IntegrationTests;

public sealed class StayTests
{
    private sealed record Actor(Guid Id, Guid Session, string Role, HttpClient Client, string Csrf);
    [Fact]
    public async Task Check_in_and_checkout_are_atomic_and_preserve_the_price()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await IdentityMigrationTests.MigrateWithHostAsync(db);
        await using var sql=new NpgsqlConnection(db);await sql.OpenAsync();
        async Task<object?> Scalar(string query){await using var cmd=new NpgsqlCommand(query,sql);return await cmd.ExecuteScalarAsync();}
        var users=new List<(Guid Id,Guid Session,string Role)>();
        foreach(var role in new[]{"CUSTOMER","ADMIN","RECEPTIONIST"})
        {
            var id=Guid.NewGuid();var session=Guid.NewGuid();var email=$"{id:N}@example.test";
            await Scalar($"""
                INSERT INTO identity.users(id,name,active,role_version,version,created_at,user_name,normalized_user_name,email,normalized_email,email_confirmed,password_hash,security_stamp,concurrency_stamp,phone_number_confirmed,two_factor_enabled,lockout_enabled,access_failed_count)
                VALUES('{id:D}','Sintético',true,1,1,clock_timestamp(),'{email}','{email.ToUpperInvariant()}','{email}','{email.ToUpperInvariant()}',false,'fixture-only','fixture','fixture',false,false,false,0);
                INSERT INTO identity.user_roles(user_id,role_id) SELECT '{id:D}',id FROM identity.roles WHERE name='{role}';
                INSERT INTO identity.sessions(id,user_id,created_at,last_seen_at,role_version) VALUES('{session:D}','{id:D}',clock_timestamp(),clock_timestamp(),1);
                """);users.Add((id,session,role));
        }
        var owner=users[0].Id;var type=Guid.NewGuid();
        await Scalar($"""
            INSERT INTO rooms.room_types(id,name,normalized_name,description,capacity,active,version) VALUES('{type:D}','Estancia','ESTANCIA','Sintético',2,true,1);
            INSERT INTO website.policies VALUES('stay-fixture',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp());
            INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('stay-fixture',1,'Sintético','Sintético');
            CREATE TABLE reservations.test_operational_blocks(room_id uuid NOT NULL,kind text NOT NULL,period daterange NOT NULL,closed_at timestamptz);
            """);
        async Task<(Guid Room,Guid Reservation)> Seed(int arrivalDay,int departureDay,bool confirmed=true,string occupancy="LIBRE",string cleaning="LIMPIA")
        {
            var room=Guid.NewGuid();var id=Guid.NewGuid();var number=room.ToString("N")[..12];
            await Scalar($"""
                INSERT INTO rooms.rooms(id,number,normalized_number,type_id,capacity,active,published,occupancy,cleaning,version) VALUES('{room:D}','{number}','{number}','{type:D}',2,true,false,'{occupancy}','{cleaning}',1);
                INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
                SELECT '{id:D}','{id:N}','{room:D}','{owner:D}','{owner:D}','WEB','PENDIENTE',daterange((clock_timestamp() AT TIME ZONE 'America/Lima')::date+{arrivalDay},(clock_timestamp() AT TIME ZONE 'America/Lima')::date+{departureDay},'[)'),1,123.45,'PEN','stay-fixture',1,t,t+interval '15 minutes',1 FROM (SELECT clock_timestamp() AS t) q;
                INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) SELECT id,room_id,period,status FROM reservations.reservations WHERE id='{id:D}';
                INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at) VALUES(gen_random_uuid(),'{id:D}',1,NULL,'PENDIENTE',clock_timestamp());
                """);
            if(confirmed)await Scalar($"""
                INSERT INTO billing.payment_attempts(id,reservation_id,amount,currency,status,scenario,recorded_at,recorded_by) VALUES(gen_random_uuid(),'{id:D}',123.45,'PEN','APROBADO','STANDARD_DEMO',clock_timestamp(),'{owner:D}');
                UPDATE reservations.reservations SET status='CONFIRMADA',version=version+1 WHERE id='{id:D}';
                INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at) VALUES(gen_random_uuid(),'{id:D}',2,'PENDIENTE','CONFIRMADA',clock_timestamp());
                """);
            return (room,id);
        }
        using var rsa=RSA.Create(2048);var csr=new CertificateRequest("CN=localhost",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        using var cert=csr.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2),DateTimeOffset.UtcNow.AddHours(1));var password=Guid.NewGuid().ToString("N");
        using var tls=X509CertificateLoader.LoadPkcs12(cert.Export(X509ContentType.Pfx,password),password);
        var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow,TimeZoneInfo.FindSystemTimeZoneById("America/Lima")).DateTime);
        var fixtureTime=new DateTimeOffset(today.ToDateTime(new TimeOnly(20,0)),TimeSpan.Zero);
        var (app,url)=await ReservationFixtureHost.StartAsync(db,tls,fixtureTime);var actors=new List<Actor>();
        try
        {
            foreach(var user in users)
            {
                var client=new HttpClient(new HttpClientHandler{ServerCertificateCustomValidationCallback=(_,c,_,_)=>c?.GetCertHashString()==cert.GetCertHashString()}){BaseAddress=url};
                client.DefaultRequestHeaders.Add("X-Test-Actor",user.Id.ToString());client.DefaultRequestHeaders.Add("X-Test-Session",user.Session.ToString());client.DefaultRequestHeaders.Add("X-Test-Role",user.Role);
                var csrf=(await client.GetFromJsonAsync<JsonElement>("auth/csrf")).GetProperty("requestToken").GetString()!;actors.Add(new(user.Id,user.Session,user.Role,client,csrf));
            }
            async Task<HttpResponseMessage> Post(Actor actor,Guid id,bool checkIn,Guid key,bool csrf=true,bool verified=true)
            {
                using var request=new HttpRequestMessage(HttpMethod.Post,$"operations/reservations/{id:D}/check-{(checkIn?"in":"out")}") {Content=JsonContent.Create(checkIn?(object)new {identityVerified=verified}:new {})};
                request.Headers.Add("Idempotency-Key",key.ToString("D"));if(csrf)request.Headers.Add("X-CSRF-TOKEN",actor.Csrf);return await actor.Client.SendAsync(request);
            }
            var pending=await Seed(0,2,false);
            Assert.Equal(HttpStatusCode.Conflict,(await Post(actors[1],pending.Reservation,true,Guid.NewGuid())).StatusCode);
            var tomorrow=await Seed(1,2);Assert.Equal(HttpStatusCode.Conflict,(await Post(actors[1],tomorrow.Reservation,true,Guid.NewGuid())).StatusCode);
            var occupied=await Seed(0,1,occupancy:"OCUPADA");Assert.Equal(HttpStatusCode.Conflict,(await Post(actors[1],occupied.Reservation,true,Guid.NewGuid())).StatusCode);
            var dirty=await Seed(0,1,cleaning:"PENDIENTE");Assert.Equal(HttpStatusCode.Conflict,(await Post(actors[1],dirty.Reservation,true,Guid.NewGuid())).StatusCode);
            var blocked=await Seed(0,1);await Scalar($"INSERT INTO reservations.test_operational_blocks VALUES('{blocked.Room:D}','CRITICAL',daterange(current_date,current_date+1,'[)'),NULL)");
            Assert.Equal(HttpStatusCode.Conflict,(await Post(actors[1],blocked.Reservation,true,Guid.NewGuid())).StatusCode);
            var unknown=await Seed(0,1);var (unavailableApp,unavailableUrl)=await ReservationFixtureHost.StartAsync(db,tls,fixtureTime,true);
            try
            {
                using var unavailableClient=new HttpClient(new HttpClientHandler{ServerCertificateCustomValidationCallback=(_,c,_,_)=>c?.GetCertHashString()==cert.GetCertHashString()}){BaseAddress=unavailableUrl};
                unavailableClient.DefaultRequestHeaders.Add("X-Test-Actor",actors[1].Id.ToString());unavailableClient.DefaultRequestHeaders.Add("X-Test-Session",actors[1].Session.ToString());unavailableClient.DefaultRequestHeaders.Add("X-Test-Role","ADMIN");
                var token=(await unavailableClient.GetFromJsonAsync<JsonElement>("auth/csrf")).GetProperty("requestToken").GetString()!;
                Assert.Equal(HttpStatusCode.ServiceUnavailable,(await Post(new(actors[1].Id,actors[1].Session,"ADMIN",unavailableClient,token),unknown.Reservation,true,Guid.NewGuid())).StatusCode);
                Assert.Equal("CONFIRMADA",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{unknown.Reservation:D}'"));
            }
            finally {await unavailableApp.StopAsync();await unavailableApp.DisposeAsync();}
            var current=await Seed(0,2);
            // The fixture supplies claims itself; the database must still reject a forged staff role.
            actors[0].Client.DefaultRequestHeaders.Remove("X-Test-Role");actors[0].Client.DefaultRequestHeaders.Add("X-Test-Role","ADMIN");
            Assert.Equal(HttpStatusCode.Forbidden,(await Post(actors[0],current.Reservation,true,Guid.NewGuid())).StatusCode);
            actors[0].Client.DefaultRequestHeaders.Remove("X-Test-Role");actors[0].Client.DefaultRequestHeaders.Add("X-Test-Role","CUSTOMER");
            Assert.Equal(HttpStatusCode.BadRequest,(await Post(actors[1],current.Reservation,true,Guid.NewGuid(),false)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,(await Post(actors[1],current.Reservation,true,Guid.NewGuid(),verified:false)).StatusCode);
            var firstKey=Guid.NewGuid();var secondKey=Guid.NewGuid();
            var race=await Task.WhenAll(Post(actors[1],current.Reservation,true,firstKey),Post(actors[2],current.Reservation,true,secondKey));
            Assert.Single(race,x=>x.StatusCode==HttpStatusCode.OK);Assert.Single(race,x=>x.StatusCode==HttpStatusCode.Conflict);
            var winner=race[0].StatusCode==HttpStatusCode.OK?actors[1]:actors[2];var winningKey=race[0].StatusCode==HttpStatusCode.OK?firstKey:secondKey;
            using(var replay=await Post(winner,current.Reservation,true,winningKey)){Assert.Equal(HttpStatusCode.OK,replay.StatusCode);Assert.True(replay.Headers.Contains("Idempotency-Replayed"));}
            Assert.Equal(HttpStatusCode.Conflict,(await Post(winner,current.Reservation,true,winningKey,verified:false)).StatusCode);
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM reservations.stays WHERE reservation_id='{current.Reservation:D}' AND checked_out_at IS NULL"));
            using(var cancel=new HttpRequestMessage(HttpMethod.Post,$"reservations/{current.Reservation:D}/cancel"){Content=JsonContent.Create(new {confirmed=true,reason="Sintético"})})
            {
                cancel.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString("D"));cancel.Headers.Add("X-CSRF-TOKEN",actors[0].Csrf);
                Assert.Equal(HttpStatusCode.Conflict,(await actors[0].Client.SendAsync(cancel)).StatusCode);
            }
            await Scalar("CREATE FUNCTION rooms.fail_cleaning_test() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'synthetic'; END $$; CREATE TRIGGER fail_cleaning_test BEFORE INSERT ON rooms.cleaning_tasks FOR EACH ROW EXECUTE FUNCTION rooms.fail_cleaning_test()");
            var successfulAudits = $"SELECT count(*) FROM reporting.audit_entries WHERE resource_id='{current.Reservation:D}' AND outcome='SUCCESS'";
            var auditsBeforeCheckout = await Scalar(successfulAudits);
            var key=Guid.NewGuid();Assert.Equal(HttpStatusCode.ServiceUnavailable,(await Post(actors[1],current.Reservation,false,key)).StatusCode);
            Assert.Equal("CHECK_IN",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{current.Reservation:D}'"));
            Assert.Equal("OCUPADA",await Scalar($"SELECT occupancy FROM rooms.rooms WHERE id='{current.Room:D}'"));
            Assert.Equal("LIMPIA",await Scalar($"SELECT cleaning FROM rooms.rooms WHERE id='{current.Room:D}'"));
            Assert.Equal(true,await Scalar($"SELECT active FROM reservations.room_allocations WHERE reservation_id='{current.Reservation:D}'"));
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM reservations.stays WHERE reservation_id='{current.Reservation:D}' AND checked_out_at IS NULL"));
            Assert.Equal(0L,await Scalar($"SELECT count(*) FROM rooms.cleaning_tasks WHERE room_id='{current.Room:D}'"));
            Assert.Equal(auditsBeforeCheckout, await Scalar(successfulAudits));
            Assert.Equal(0L, await Scalar($"SELECT count(*) FROM reservations.outbox_events WHERE resource_id='{current.Reservation:D}' AND type='StayCheckedOut'"));
            Assert.Equal(0L, await Scalar($"SELECT count(*) FROM identity.idempotency_records WHERE key='{key:D}'"));
            Assert.Equal(0L, await Scalar($"SELECT count(*) FROM rooms.cleaning_tasks WHERE room_id='{current.Room:D}'"));
            await Scalar("DROP TRIGGER fail_cleaning_test ON rooms.cleaning_tasks");
            var done=await Post(actors[1],current.Reservation,false,key);Assert.Equal(HttpStatusCode.OK,done.StatusCode);
            using(var replay=await Post(actors[1],current.Reservation,false,key)){Assert.Equal(HttpStatusCode.OK,replay.StatusCode);Assert.True(replay.Headers.Contains("Idempotency-Replayed"));}
            using(var invalid=new HttpRequestMessage(HttpMethod.Post,$"operations/reservations/{current.Reservation:D}/check-out"){Content=JsonContent.Create(new {unexpected=true})})
            {
                invalid.Headers.Add("Idempotency-Key",key.ToString("D"));invalid.Headers.Add("X-CSRF-TOKEN",actors[1].Csrf);
                Assert.Equal(HttpStatusCode.BadRequest,(await actors[1].Client.SendAsync(invalid)).StatusCode);
            }
            Assert.Equal("FINALIZADA",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{current.Reservation:D}'"));
            Assert.Equal(false,await Scalar($"SELECT active FROM reservations.room_allocations WHERE reservation_id='{current.Reservation:D}'"));
            Assert.Equal("LIBRE",await Scalar($"SELECT occupancy FROM rooms.rooms WHERE id='{current.Room:D}'"));
            Assert.Equal("PENDIENTE",await Scalar($"SELECT cleaning FROM rooms.rooms WHERE id='{current.Room:D}'"));
            Assert.Equal(123.45m,await Scalar($"SELECT total FROM reservations.reservations WHERE id='{current.Reservation:D}'"));
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM rooms.cleaning_tasks WHERE room_id='{current.Room:D}' AND status='PENDIENTE' AND assigned_to IS NULL"));
            using(var scope=app.Services.CreateScope())
            {
                var reservations=scope.ServiceProvider.GetRequiredService<ReservationDb>();
                var inventory=scope.ServiceProvider.GetRequiredService<InventoryDb>();
                var tasks=scope.ServiceProvider.GetRequiredService<CleaningTaskDb>();
                await using var tx=await reservations.Database.BeginTransactionAsync();
                await inventory.Database.UseTransactionAsync(tx.GetDbTransaction());await tasks.Database.UseTransactionAsync(tx.GetDbTransaction());
                var commitments=new ReservationInventoryCommitments(new ReservationCommitments(reservations),new StayStore(reservations),new StayRoomOperations(inventory,tasks));
                Assert.False(await commitments.AllowsChangeAsync(current.Room,type,2,false,CancellationToken.None));
                await tx.RollbackAsync();
            }
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM reservations.outbox_events WHERE resource_id='{current.Reservation:D}' AND type='StayCheckedOut'"));
            Assert.True((long)(await Scalar($"SELECT count(*) FROM reporting.audit_entries WHERE resource_id='{current.Reservation:D}' AND outcome='SUCCESS'"))!>=2);
            var late=await Seed(-3,-2);
            var lateStay=Guid.NewGuid();
            await Scalar($"""
                INSERT INTO reservations.stays(id,reservation_id,room_id,checked_in_at,checked_in_by) VALUES('{lateStay:D}','{late.Reservation:D}','{late.Room:D}',clock_timestamp()-interval '3 days','{actors[1].Id:D}');
                UPDATE reservations.reservations SET status='CHECK_IN',version=version+1 WHERE id='{late.Reservation:D}';
                INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at) VALUES(gen_random_uuid(),'{late.Reservation:D}',3,'CONFIRMADA','CHECK_IN',clock_timestamp()-interval '3 days');
                UPDATE rooms.rooms SET occupancy='OCUPADA',version=version+1 WHERE id='{late.Room:D}';
                """);
            using(var scope=app.Services.CreateScope())
            {
                var store=scope.ServiceProvider.GetRequiredService<IReservationCreateStore>();
                Assert.True(await store.OverlapsAtAsync(late.Room,today,today.AddDays(1),DateTimeOffset.UtcNow,CancellationToken.None));
            }
            var next=Guid.NewGuid();
            await Scalar($"""
                INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
                SELECT '{next:D}','{next:N}','{late.Room:D}','{owner:D}','{owner:D}','WEB','PENDIENTE',daterange((clock_timestamp() AT TIME ZONE 'America/Lima')::date,(clock_timestamp() AT TIME ZONE 'America/Lima')::date+1,'[)'),1,123.45,'PEN','stay-fixture',1,t,t+interval '15 minutes',1 FROM (SELECT clock_timestamp() AS t) q;
                INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) SELECT id,room_id,period,status FROM reservations.reservations WHERE id='{next:D}';
                UPDATE reservations.reservations SET status='CONFIRMADA',version=version+1 WHERE id='{next:D}';
                """);
            Assert.Equal(HttpStatusCode.Conflict,(await Post(actors[1],next,true,Guid.NewGuid())).StatusCode);
            Assert.Equal(HttpStatusCode.OK,(await Post(actors[1],late.Reservation,false,Guid.NewGuid())).StatusCode);
            Assert.Equal(123.45m,await Scalar($"SELECT total FROM reservations.reservations WHERE id='{late.Reservation:D}'"));
            Assert.Equal(false,await Scalar($"SELECT active FROM reservations.room_allocations WHERE reservation_id='{late.Reservation:D}'"));
            Assert.Equal(0L,await Scalar("SELECT count(*) FROM (SELECT room_id FROM reservations.stays WHERE checked_out_at IS NULL GROUP BY room_id HAVING count(*)>1) x"));
            Assert.Equal(0L,await Scalar("SELECT count(*) FROM (SELECT stay_id FROM rooms.cleaning_tasks GROUP BY stay_id HAVING count(*)>1) x"));
        }
        finally {foreach(var actor in actors)actor.Client.Dispose();await app.StopAsync();await app.DisposeAsync();}
    }
}
