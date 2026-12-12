using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;
namespace Hv.IntegrationTests;

public sealed class CancellationTests
{
    private sealed record Actor(Guid Id,Guid Session,string Role,HttpClient Client,string Csrf);
    [Fact] public async Task Cancellations_and_reversals_are_atomic_and_respect_policy_and_locks()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await IdentityMigrationTests.MigrateWithHostAsync(db);
        await using var sql=new NpgsqlConnection(db);await sql.OpenAsync();
        async Task<object?> Scalar(string query){await using var cmd=new NpgsqlCommand(query,sql);return await cmd.ExecuteScalarAsync();}
        var users=new List<(Guid Id,Guid Session,string Role)>();
        foreach(var role in new[]{"CUSTOMER","ADMIN","RECEPTIONIST","CUSTOMER"})
        {
            var id=Guid.NewGuid();var session=Guid.NewGuid();var email=$"{id:N}@example.test";
            await Scalar($"""
                INSERT INTO identity.users(id,name,active,role_version,version,created_at,user_name,normalized_user_name,email,normalized_email,email_confirmed,password_hash,security_stamp,concurrency_stamp,phone_number_confirmed,two_factor_enabled,lockout_enabled,access_failed_count)
                VALUES('{id:D}','Sintético',true,1,1,clock_timestamp(),'{email}','{email.ToUpperInvariant()}','{email}','{email.ToUpperInvariant()}',false,'fixture-only','fixture','fixture',false,false,false,0);
                INSERT INTO identity.user_roles(user_id,role_id) SELECT '{id:D}',id FROM identity.roles WHERE name='{role}';
                INSERT INTO identity.sessions(id,user_id,created_at,last_seen_at,role_version) VALUES('{session:D}','{id:D}',clock_timestamp(),clock_timestamp(),1);
                """);users.Add((id,session,role));
        }
        var owner=users[0].Id;var type=Guid.NewGuid();var room=Guid.NewGuid();var incident=Guid.NewGuid();
        await Scalar($"""
            INSERT INTO rooms.room_types(id,name,normalized_name,description,capacity,active,version) VALUES('{type:D}','Cancelación','CANCELACION','Sintético',2,true,1);
            INSERT INTO rooms.rooms(id,number,normalized_number,type_id,capacity,active,published,occupancy,cleaning,version) VALUES('{room:D}','C','C','{type:D}',2,true,false,'LIBRE','LIMPIA',1);
            INSERT INTO website.policies VALUES('cancel-fixture',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp());
            INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('cancel-fixture',1,'Sintético','Sintético');
            INSERT INTO website.policies VALUES('historical-fixture',TIME '00:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',false,clock_timestamp());
            INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('historical-fixture',1,'Histórica','Histórica');
            CREATE TABLE reservations.test_critical_incidents(id uuid PRIMARY KEY,room_id uuid NOT NULL,is_critical boolean NOT NULL,active boolean NOT NULL);
            INSERT INTO reservations.test_critical_incidents VALUES('{incident:D}','{room:D}',true,true);
            """);
        async Task<Guid> Seed(int day,bool paid=false,bool checkedIn=false,string created="clock_timestamp()",string policy="cancel-fixture")
        {
            var id=Guid.NewGuid();await Scalar($"""
                INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
                SELECT '{id:D}','{id:N}','{room:D}','{owner:D}','{owner:D}','WEB','PENDIENTE',daterange((clock_timestamp() AT TIME ZONE 'America/Lima')::date+{day},(clock_timestamp() AT TIME ZONE 'America/Lima')::date+{day+1},'[)'),1,123.45,'PEN','{policy}',1,t,t+interval '15 minutes',1 FROM (SELECT {created} AS t) q;
                INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) SELECT id,room_id,period,status FROM reservations.reservations WHERE id='{id:D}';
                INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at) VALUES(gen_random_uuid(),'{id:D}',1,NULL,'PENDIENTE',clock_timestamp());
                """);
            if(paid)await Scalar($"""
                INSERT INTO billing.payment_attempts(id,reservation_id,amount,currency,status,scenario,recorded_at,recorded_by) VALUES(gen_random_uuid(),'{id:D}',123.45,'PEN','APROBADO','STANDARD_DEMO',clock_timestamp(),'{owner:D}');
                UPDATE reservations.reservations SET status='CONFIRMADA',version=version+1 WHERE id='{id:D}';
                INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at) VALUES(gen_random_uuid(),'{id:D}',2,'PENDIENTE','CONFIRMADA',clock_timestamp());
                """);
            if(checkedIn)await Scalar($"UPDATE reservations.reservations SET status='CHECK_IN',version=version+1 WHERE id='{id:D}'");
            return id;
        }
        using var rsa=RSA.Create(2048);var csr=new CertificateRequest("CN=localhost",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        using var cert=csr.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2),DateTimeOffset.UtcNow.AddHours(1));var password=Guid.NewGuid().ToString("N");
        using var tls=X509CertificateLoader.LoadPkcs12(cert.Export(X509ContentType.Pfx,password),password);
        var (app,url)=await ReservationFixtureHost.StartAsync(db,tls);var clients=new List<Actor>();
        try
        {
            foreach(var user in users)
            {
                var client=new HttpClient(new HttpClientHandler{ServerCertificateCustomValidationCallback=(_,c,_,_)=>c?.GetCertHashString()==cert.GetCertHashString()}){BaseAddress=url};
                client.DefaultRequestHeaders.Add("X-Test-Actor",user.Id.ToString());client.DefaultRequestHeaders.Add("X-Test-Session",user.Session.ToString());client.DefaultRequestHeaders.Add("X-Test-Role",user.Role);
                var csrf=(await client.GetFromJsonAsync<JsonElement>("auth/csrf")).GetProperty("requestToken").GetString()!;clients.Add(new(user.Id,user.Session,user.Role,client,csrf));
            }
            async Task<HttpResponseMessage> Post(Actor actor,string path,object body,Guid key,bool csrf=true)
            {
                using var req=new HttpRequestMessage(HttpMethod.Post,path){Content=JsonContent.Create(body)};req.Headers.Add("Idempotency-Key",key.ToString("D"));
                if(csrf)req.Headers.Add("X-CSRF-TOKEN",actor.Csrf);return await actor.Client.SendAsync(req);
            }
            Task<HttpResponseMessage> Cancel(Actor actor,Guid id,Guid key,bool csrf=true)=>Post(actor,$"reservations/{id:D}/cancel",new {confirmed=true,reason="Motivo sintético"},key,csrf);
            var pending=await Seed(10);var pendingKey=Guid.NewGuid();
            Assert.Equal(HttpStatusCode.BadRequest,(await Cancel(clients[0],pending,Guid.NewGuid(),false)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,(await Cancel(clients[3],pending,Guid.NewGuid())).StatusCode);
            Assert.Equal(HttpStatusCode.OK,(await Cancel(clients[0],pending,pendingKey)).StatusCode);
            Assert.Equal(false,await Scalar($"SELECT active FROM reservations.room_allocations WHERE reservation_id='{pending:D}'"));
            using(var replay=await Cancel(clients[0],pending,pendingKey)){Assert.Equal(HttpStatusCode.OK,replay.StatusCode);Assert.True(replay.Headers.Contains("Idempotency-Replayed"));}
            Assert.Equal(HttpStatusCode.Conflict,(await Post(clients[0],$"reservations/{pending:D}/cancel",new {confirmed=true,reason="Otro motivo"},pendingKey)).StatusCode);
            var paid=await Seed(12,true);var simultaneous=await Task.WhenAll(Cancel(clients[0],paid,Guid.NewGuid()),Cancel(clients[1],paid,Guid.NewGuid()));
            Assert.Single(simultaneous,x=>x.StatusCode==HttpStatusCode.OK);Assert.Single(simultaneous,x=>x.StatusCode==HttpStatusCode.Conflict);
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM billing.payment_reversals WHERE reservation_id='{paid:D}' AND amount=123.45"));
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM reservations.outbox_events WHERE resource_id='{paid:D}' AND type='ReservationCancelled'"));
            var payment=(Guid)(await Scalar($"SELECT id FROM billing.payment_attempts WHERE reservation_id='{paid:D}' AND status='APROBADO'"))!;
            var view=await clients[0].Client.GetFromJsonAsync<JsonElement>($"reservations/{paid:D}/payments/{payment:D}");Assert.Equal("123.45",view.GetProperty("reversal").GetProperty("amount").GetString());
            var tooLate=await Seed(-2,true);Assert.Equal(HttpStatusCode.Conflict,(await Cancel(clients[0],tooLate,Guid.NewGuid())).StatusCode);
            var historical=await Seed(0,true,policy:"historical-fixture");Assert.Equal(HttpStatusCode.Conflict,(await Cancel(clients[0],historical,Guid.NewGuid())).StatusCode);
            var noShow=await Seed(-4,true);Assert.Equal(HttpStatusCode.OK,(await Post(clients[2],$"operations/reservations/{noShow:D}/no-show",new {reason="No llegó"},Guid.NewGuid())).StatusCode);
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM reservations.reservation_history WHERE reservation_id='{noShow:D}' AND reason_code='NO_SHOW'"));
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM billing.payment_reversals WHERE reservation_id='{noShow:D}' AND reason_code='NO_SHOW' AND (recorded_at AT TIME ZONE 'America/Lima')::date=(clock_timestamp() AT TIME ZONE 'America/Lima')::date"));
            var early=await Seed(14,true);Assert.Equal(HttpStatusCode.Conflict,(await Post(clients[2],$"operations/reservations/{early:D}/no-show",new {reason="No llegó"},Guid.NewGuid())).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,(await Post(clients[2],$"operations/reservations/{early:D}/no-show",new {reason=" "},Guid.NewGuid())).StatusCode);
            var checkedIn=await Seed(16,true,true);Assert.Equal(HttpStatusCode.Conflict,(await Cancel(clients[0],checkedIn,Guid.NewGuid())).StatusCode);
            var critical=await Seed(18,true);Assert.Equal(HttpStatusCode.Conflict,(await Post(clients[1],$"admin/reservations/{critical:D}/critical-cancellation",new {incidentId=Guid.NewGuid(),reason="Crítica"},Guid.NewGuid())).StatusCode);
            Assert.Equal(HttpStatusCode.OK,(await Post(clients[1],$"admin/reservations/{critical:D}/critical-cancellation",new {incidentId=incident,reason="Crítica"},Guid.NewGuid())).StatusCode);
            var expired=await Seed(20,false,false,"clock_timestamp()-interval '16 minutes'");var expiredKey=Guid.NewGuid();
            Assert.Equal(HttpStatusCode.Conflict,(await Cancel(clients[0],expired,expiredKey)).StatusCode);Assert.Equal("EXPIRADA",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{expired:D}'"));
            await NotificationsProducerChecks.DeliverReservationEventsAsync(app,db,expired,owner);
            var rollback=await Seed(22,true);var rollbackKey=Guid.NewGuid();
            await Scalar("CREATE FUNCTION reporting.fail_cancellation_test() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'synthetic'; END $$; CREATE TRIGGER fail_cancellation_test BEFORE INSERT ON reporting.audit_entries FOR EACH ROW EXECUTE FUNCTION reporting.fail_cancellation_test()");
            Assert.Equal(HttpStatusCode.ServiceUnavailable,(await Cancel(clients[0],rollback,rollbackKey)).StatusCode);
            Assert.Equal("CONFIRMADA",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{rollback:D}'"));
            Assert.Equal(0L,await Scalar($"SELECT count(*) FROM billing.payment_reversals WHERE reservation_id='{rollback:D}'"));
            Assert.Equal(true,await Scalar($"SELECT active FROM reservations.room_allocations WHERE reservation_id='{rollback:D}'"));
            Assert.Equal(0L,await Scalar($"SELECT count(*) FROM reservations.outbox_events WHERE resource_id='{rollback:D}'"));
            Assert.Equal(0L,await Scalar($"SELECT count(*) FROM identity.idempotency_records WHERE key='{rollbackKey:D}'"));
            await Scalar("DROP TRIGGER fail_cancellation_test ON reporting.audit_entries");Assert.Equal(HttpStatusCode.OK,(await Cancel(clients[0],rollback,rollbackKey)).StatusCode);
            var race=await Seed(24);await using(var locker=new NpgsqlConnection(db))
            {
                await locker.OpenAsync();await using var tx=await locker.BeginTransactionAsync();
                await using(var cmd=new NpgsqlCommand($"SELECT id FROM rooms.rooms WHERE id='{room:D}' FOR UPDATE",locker,tx))await cmd.ExecuteScalarAsync();
                var paying=Post(clients[0],$"reservations/{race:D}/payments",new {scenario="STANDARD_DEMO"},Guid.NewGuid());
                var cancelling=Cancel(clients[1],race,Guid.NewGuid());var blocked=false;
                for(var i=0;i<40;i++){if((long)(await Scalar("SELECT count(*) FROM pg_stat_activity WHERE datname=current_database() AND cardinality(pg_blocking_pids(pid))>0"))!>0){blocked=true;break;}await Task.Delay(20);}
                Assert.True(blocked,"No se observó contención de PostgreSQL.");await tx.CommitAsync();
                var results=await Task.WhenAll(paying,cancelling);Assert.Equal(HttpStatusCode.OK,results[1].StatusCode);
                Assert.True(results[0].StatusCode is HttpStatusCode.Created or HttpStatusCode.Conflict);
            }
            Assert.Equal(0L,await Scalar("SELECT count(*) FROM (SELECT reservation_id FROM billing.payment_reversals GROUP BY reservation_id HAVING count(*)>1) x"));
            Assert.Equal(0L,await Scalar("SELECT count(*) FROM reservations.room_allocations WHERE reservation_status='CANCELADA' AND active"));
            Assert.Equal(0L,await Scalar("SELECT count(*) FROM billing.payment_reversals r JOIN billing.payment_attempts p ON p.id=r.payment_id WHERE r.amount<>p.amount OR r.currency<>p.currency"));
            Assert.Equal(0L,await Scalar("SELECT count(*) FROM reservations.reservations r WHERE r.status='CANCELADA' AND EXISTS(SELECT FROM billing.payment_attempts p WHERE p.reservation_id=r.id AND p.status='APROBADO') AND NOT EXISTS(SELECT FROM billing.payment_reversals x WHERE x.reservation_id=r.id)"));
            Assert.True((long)(await Scalar($"SELECT count(*) FROM reporting.audit_entries WHERE resource_id='{paid:D}' AND outcome='SUCCESS'"))!>=1);
            var optionalReason=await Seed(26);Assert.Equal(HttpStatusCode.OK,(await Post(clients[0],$"reservations/{optionalReason:D}/cancel",new {confirmed=true,reason=(string?)null},Guid.NewGuid())).StatusCode);
        }
        finally{foreach(var actor in clients)actor.Client.Dispose();await app.StopAsync();await app.DisposeAsync();}
    }
}
