using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Hv.Reservations.Application;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Hv.IntegrationTests;

public sealed class SimulatedPaymentTests
{
    [Fact]
    public async Task Payments_are_atomic_idempotent_private_and_use_the_post_lock_clock()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await IdentityMigrationTests.MigrateWithHostAsync(db);
        await using var sql=new NpgsqlConnection(db);await sql.OpenAsync();
        async Task<object?> Scalar(string text){await using var cmd=new NpgsqlCommand(text,sql);return await cmd.ExecuteScalarAsync();}
        var actor=Guid.NewGuid();var session=Guid.NewGuid();var other=Guid.NewGuid();var otherSession=Guid.NewGuid();var type=Guid.NewGuid();var room=Guid.NewGuid();
        await Scalar($"""
            INSERT INTO identity.users(id,name,active,role_version,version,created_at,user_name,normalized_user_name,email,normalized_email,email_confirmed,password_hash,security_stamp,concurrency_stamp,phone_number_confirmed,two_factor_enabled,lockout_enabled,access_failed_count)
            VALUES('{actor:D}','Sintético',true,1,1,clock_timestamp(),'A@EXAMPLE.TEST','A@EXAMPLE.TEST','A@EXAMPLE.TEST','A@EXAMPLE.TEST',false,'fixture-only','fixture','fixture',false,false,false,0),
                  ('{other:D}','Sintético',true,1,1,clock_timestamp(),'B@EXAMPLE.TEST','B@EXAMPLE.TEST','B@EXAMPLE.TEST','B@EXAMPLE.TEST',false,'fixture-only','fixture','fixture',false,false,false,0);
            INSERT INTO identity.user_roles(user_id,role_id) SELECT u.id,r.id FROM identity.users u CROSS JOIN identity.roles r WHERE u.id IN ('{actor:D}','{other:D}') AND r.name='CUSTOMER';
            INSERT INTO identity.sessions(id,user_id,created_at,last_seen_at,role_version) VALUES
              ('{session:D}','{actor:D}',clock_timestamp(),clock_timestamp(),1),('{otherSession:D}','{other:D}',clock_timestamp(),clock_timestamp(),1);
            INSERT INTO rooms.room_types(id,name,normalized_name,description,capacity,active,version) VALUES('{type:D}','Pago','PAGO','Sintético',2,true,1);
            INSERT INTO rooms.rooms(id,number,normalized_number,type_id,capacity,active,published,occupancy,cleaning,version) VALUES('{room:D}','P','P','{type:D}',2,true,false,'LIBRE','LIMPIA',1);
            INSERT INTO website.policies VALUES('payment-fixture',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp());
            INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('payment-fixture',1,'Sintético','Sintético');
            """);
        async Task<Guid> Seed(int day,string created="clock_timestamp()")
        {
            var id=Guid.NewGuid();await Scalar($"""
                INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
                SELECT '{id:D}','{id:N}','{room:D}','{actor:D}','{actor:D}','WEB','PENDIENTE',daterange(CURRENT_DATE+{day},CURRENT_DATE+{day+1},'[)'),1,123.45,'PEN','payment-fixture',1,t,t+interval '15 minutes',1 FROM (SELECT {created} AS t) q;
                INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) SELECT id,room_id,period,status FROM reservations.reservations WHERE id='{id:D}';
                INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at) VALUES(gen_random_uuid(),'{id:D}',1,NULL,'PENDIENTE',clock_timestamp());
                """);return id;
        }
        using var rsa=RSA.Create(2048);var csr=new CertificateRequest("CN=localhost",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        using var cert=csr.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2),DateTimeOffset.UtcNow.AddHours(1));var pwd=Guid.NewGuid().ToString("N");
        using var tls=X509CertificateLoader.LoadPkcs12(cert.Export(X509ContentType.Pfx,pwd),pwd);
        var (app,url)=await ReservationFixtureHost.StartAsync(db,tls);
        var (secondApp,_)=await ReservationFixtureHost.StartAsync(db,tls);
        HttpClient Client(Guid id,Guid sid)
        {
            var client=new HttpClient(new HttpClientHandler{ServerCertificateCustomValidationCallback=(_,c,_,_)=>c?.GetCertHashString()==cert.GetCertHashString()}){BaseAddress=url};
            client.DefaultRequestHeaders.Add("X-Test-Actor",id.ToString());client.DefaultRequestHeaders.Add("X-Test-Session",sid.ToString());client.DefaultRequestHeaders.Add("X-Test-Role","CUSTOMER");return client;
        }
        using var client=Client(actor,session);using var stranger=Client(other,otherSession);
        try
        {
            var csrf=(await client.GetFromJsonAsync<JsonElement>("auth/csrf")).GetProperty("requestToken").GetString()!;
            async Task<HttpResponseMessage> Pay(Guid reservation,Guid key,string scenario="STANDARD_DEMO",object? payload=null,bool withCsrf=true)
            {
                using var req=new HttpRequestMessage(HttpMethod.Post,$"reservations/{reservation:D}/payments"){Content=JsonContent.Create(payload??new {scenario})};
                req.Headers.Add("Idempotency-Key",key.ToString("D"));if(withCsrf)req.Headers.Add("X-CSRF-TOKEN",csrf);return await client.SendAsync(req);
            }
            var id=await Seed(10);var rejectKey=Guid.NewGuid();var originalExpiry=await Scalar($"SELECT expires_at FROM reservations.reservations WHERE id='{id:D}'");
            Assert.Equal(HttpStatusCode.BadRequest,(await Pay(id,Guid.NewGuid(),withCsrf:false)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,(await Pay(id,Guid.NewGuid(),payload:new {scenario="STANDARD_DEMO",amount="0.01"})).StatusCode);
            using(var rejected=await Pay(id,rejectKey,"DECLINE_DEMO"))
            {Assert.Equal(HttpStatusCode.Created,rejected.StatusCode);Assert.Equal("RECHAZADO",(await rejected.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("payment").GetProperty("status").GetString());}
            Assert.Equal("PENDIENTE",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{id:D}'"));
            Assert.Equal(originalExpiry,await Scalar($"SELECT expires_at FROM reservations.reservations WHERE id='{id:D}'"));
            using(var replay=await Pay(id,rejectKey,"DECLINE_DEMO")){Assert.Equal(HttpStatusCode.Created,replay.StatusCode);Assert.True(replay.Headers.Contains("Idempotency-Replayed"));}
            Assert.Equal(HttpStatusCode.Conflict,(await Pay(id,rejectKey)).StatusCode);
            var key=Guid.NewGuid();using var approved=await Pay(id,key);Assert.Equal(HttpStatusCode.Created,approved.StatusCode);
            var result=await approved.Content.ReadFromJsonAsync<JsonElement>();var payment=result.GetProperty("payment").GetProperty("id").GetGuid();
            Assert.Equal("123.45",result.GetProperty("payment").GetProperty("amount").GetString());
            Assert.Equal("CONFIRMADA",result.GetProperty("reservation").GetProperty("status").GetString());
            Assert.Equal(HttpStatusCode.Created,(await Pay(id,key)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,(await stranger.GetAsync($"reservations/{id:D}/payments/{payment:D}")).StatusCode);
            var receipt=await client.GetFromJsonAsync<JsonElement>($"reservations/{id:D}/payments/{payment:D}");Assert.Contains("DEMOSTRACIÓN",receipt.GetProperty("label").GetString());
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM reservations.outbox_events WHERE resource_id='{id:D}' AND type='ReservationConfirmed'"));
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM reporting.audit_entries WHERE resource_id='{id:D}' AND outcome='SUCCESS' AND actor_id='{actor:D}' AND action='RESOURCE_CHANGED' AND at >= (SELECT recorded_at FROM billing.payment_attempts WHERE id='{payment:D}')"));
            var concurrent=await Seed(12);var concurrentResults=await Task.WhenAll(Enumerable.Range(0,8).Select(_=>Pay(concurrent,Guid.NewGuid())));
            Assert.Single(concurrentResults,x=>x.StatusCode==HttpStatusCode.Created);Assert.Equal(7,concurrentResults.Count(x=>x.StatusCode==HttpStatusCode.Conflict));
            foreach(var response in concurrentResults)response.Dispose();
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM billing.payment_attempts WHERE reservation_id='{concurrent:D}' AND status='APROBADO'"));
            Assert.Equal("CONFIRMADA",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{concurrent:D}'"));
            var expired=await Seed(14,"clock_timestamp()-interval '16 minutes'");var expiredKey=Guid.NewGuid();Assert.Equal(HttpStatusCode.Conflict,(await Pay(expired,expiredKey)).StatusCode);
            Assert.Equal("EXPIRADA",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{expired:D}'"));
            await NotificationsProducerChecks.DeliverReservationEventsAsync(app,db,expired,actor);
            using(var replay=await Pay(expired,expiredKey)){Assert.Equal(HttpStatusCode.Conflict,replay.StatusCode);Assert.True(replay.Headers.Contains("Idempotency-Replayed"));}
            var rollback=await Seed(15);var rollbackKey=Guid.NewGuid();
            await Scalar("CREATE FUNCTION reporting.fail_payment_test() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'synthetic'; END $$; CREATE TRIGGER fail_payment_test BEFORE INSERT ON reporting.audit_entries FOR EACH ROW EXECUTE FUNCTION reporting.fail_payment_test()");
            Assert.Equal(HttpStatusCode.ServiceUnavailable,(await Pay(rollback,rollbackKey)).StatusCode);
            Assert.Equal("PENDIENTE",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{rollback:D}'"));
            Assert.Equal(0L,await Scalar($"SELECT count(*) FROM billing.payment_attempts WHERE reservation_id='{rollback:D}'"));
            Assert.Equal(0L,await Scalar($"SELECT count(*) FROM reservations.outbox_events WHERE resource_id='{rollback:D}'"));
            Assert.Equal(0L,await Scalar($"SELECT count(*) FROM reservations.reservation_history WHERE reservation_id='{rollback:D}' AND to_status='CONFIRMADA'"));
            Assert.Equal(true,await Scalar($"SELECT active FROM reservations.room_allocations WHERE reservation_id='{rollback:D}'"));
            Assert.Equal(0L,await Scalar($"SELECT count(*) FROM identity.idempotency_records WHERE key='{rollbackKey:D}'"));
            await Scalar("DROP TRIGGER fail_payment_test ON reporting.audit_entries");Assert.Equal(HttpStatusCode.Created,(await Pay(rollback,rollbackKey)).StatusCode);
            var boundary=await Seed(16,"clock_timestamp()-interval '14 minutes 59 seconds'");
            await using(var locker=new NpgsqlConnection(db))
            {
                await locker.OpenAsync();await using var tx=await locker.BeginTransactionAsync();
                await using(var lockRoom=new NpgsqlCommand($"SELECT id FROM rooms.rooms WHERE id='{room:D}' FOR UPDATE",locker,tx))await lockRoom.ExecuteScalarAsync();
                var request=Pay(boundary,Guid.NewGuid());
                var blocked=false;for(var i=0;i<30;i++){if((long)(await Scalar("SELECT count(*) FROM pg_stat_activity WHERE datname=current_database() AND cardinality(pg_blocking_pids(pid))>0"))!>0){blocked=true;break;}await Task.Delay(20);}
                Assert.True(blocked,"No se observó la espera de bloqueo.");
                for(var i=0;i<80 && !(bool)(await Scalar($"SELECT clock_timestamp()>=expires_at FROM reservations.reservations WHERE id='{boundary:D}'"))!;i++)await Task.Delay(20);
                Assert.Equal(true,await Scalar($"SELECT clock_timestamp()>=expires_at FROM reservations.reservations WHERE id='{boundary:D}'"));
                await using var scope=secondApp.Services.CreateAsyncScope();var expiry=scope.ServiceProvider.GetRequiredService<IExpiryCoordinator>();
                var expiryRequest=expiry.ExpireRoomAsync(room,default);await Task.Delay(50);await tx.CommitAsync();
                Assert.Equal(HttpStatusCode.Conflict,(await request).StatusCode);
                await expiryRequest;
            }
            Assert.Equal("EXPIRADA",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{boundary:D}'"));
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM reservations.outbox_events WHERE resource_id='{boundary:D}' AND type='ReservationExpired'"));
            var inconsistent=await Seed(18);await Scalar($"DELETE FROM reservations.room_allocations WHERE reservation_id='{inconsistent:D}'");
            Assert.Equal(HttpStatusCode.ServiceUnavailable,(await Pay(inconsistent,Guid.NewGuid())).StatusCode);
            Assert.Equal(0L,await Scalar($"SELECT count(*) FROM billing.payment_attempts WHERE reservation_id='{inconsistent:D}'"));
            Assert.Equal(0L,await Scalar("SELECT count(*) FROM (SELECT reservation_id FROM billing.payment_attempts WHERE status='APROBADO' GROUP BY reservation_id HAVING count(*)>1) q"));
            Assert.Equal(0L,await Scalar("SELECT count(*) FROM (SELECT id FROM billing.payment_attempts WHERE status='APROBADO' GROUP BY id HAVING count(*)>1) q")); // A receipt is the payment projection by this ID.
            Assert.Equal(0L,await Scalar("SELECT count(*) FROM reservations.reservations r WHERE r.status='CONFIRMADA' AND NOT EXISTS(SELECT FROM billing.payment_attempts p WHERE p.reservation_id=r.id AND p.status='APROBADO')"));
            Assert.Equal(0L,await Scalar("SELECT count(*) FROM billing.payment_attempts p JOIN reservations.reservations r ON r.id=p.reservation_id WHERE p.status='APROBADO' AND r.status IN ('PENDIENTE','EXPIRADA')"));
            Assert.Equal(0L,await Scalar("SELECT count(*) FROM billing.payment_attempts p JOIN reservations.reservations r ON r.id=p.reservation_id WHERE p.amount<>r.total OR p.currency<>r.currency"));
        }
        finally {await secondApp.StopAsync();await secondApp.DisposeAsync();await app.StopAsync();await app.DisposeAsync();}
    }
}
