using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Hv.IntegrationTests;
public sealed partial class HttpsCsrfTests
{
    [Fact]
    public async Task Operational_conflicts_serialize_on_the_shared_room_lock()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await IdentityMigrationTests.MigrateWithHostAsync(db);
        var password=Guid.NewGuid().ToString("N");await InitialAdministratorTests.RunBootstrap(db,password);
        await using var sql=new NpgsqlConnection(db);await sql.OpenAsync();
        async Task<object?> Scalar(string query){await using var cmd=new NpgsqlCommand(query,sql);return await cmd.ExecuteScalarAsync();}
        var admin=(Guid)(await Scalar("SELECT id FROM identity.users WHERE normalized_email='ADMIN@EXAMPLE.TEST'"))!;
        var reception=Guid.NewGuid();var secondAdmin=Guid.NewGuid();var type=Guid.NewGuid();var r1=Guid.NewGuid();var r2=Guid.NewGuid();var r3=Guid.NewGuid();var r4=Guid.NewGuid();var r5=Guid.NewGuid();var checkinReservation=Guid.NewGuid();
        await Scalar($"""
            INSERT INTO identity.users(id,name,active,role_version,version,created_at,user_name,normalized_user_name,email,normalized_email,email_confirmed,password_hash,security_stamp,concurrency_stamp,phone_number_confirmed,two_factor_enabled,lockout_enabled,access_failed_count)
            SELECT '{reception:D}','Recepción sintética',true,1,1,clock_timestamp(),'race-reception@example.test','RACE-RECEPTION@EXAMPLE.TEST','race-reception@example.test','RACE-RECEPTION@EXAMPLE.TEST',false,password_hash,gen_random_uuid()::text,gen_random_uuid()::text,false,false,false,0 FROM identity.users WHERE id='{admin:D}';
            INSERT INTO identity.user_roles(user_id,role_id) SELECT '{reception:D}',id FROM identity.roles WHERE name='RECEPTIONIST';
            INSERT INTO identity.users(id,name,active,role_version,version,created_at,user_name,normalized_user_name,email,normalized_email,email_confirmed,password_hash,security_stamp,concurrency_stamp,phone_number_confirmed,two_factor_enabled,lockout_enabled,access_failed_count)
            SELECT '{secondAdmin:D}','Admin sintético',true,1,1,clock_timestamp(),'race-admin@example.test','RACE-ADMIN@EXAMPLE.TEST','race-admin@example.test','RACE-ADMIN@EXAMPLE.TEST',false,password_hash,gen_random_uuid()::text,gen_random_uuid()::text,false,false,false,0 FROM identity.users WHERE id='{admin:D}';
            INSERT INTO identity.user_roles(user_id,role_id) SELECT '{secondAdmin:D}',id FROM identity.roles WHERE name='ADMIN';
            INSERT INTO rooms.room_types(id,name,normalized_name,description,capacity,active,version) VALUES('{type:D}','Concurrencia','CONCURRENCIA','Sintético',2,true,1);
            INSERT INTO rooms.rooms(id,number,normalized_number,type_id,capacity,active,published,occupancy,cleaning,version) VALUES
              ('{r1:D}','R1','R1','{type:D}',2,true,false,'LIBRE','LIMPIA',1),('{r2:D}','R2','R2','{type:D}',2,true,false,'LIBRE','LIMPIA',1),('{r3:D}','R3','R3','{type:D}',2,true,false,'LIBRE','LIMPIA',1),
              ('{r4:D}','R4','R4','{type:D}',2,true,false,'LIBRE','LIMPIA',1),('{r5:D}','R5','R5','{type:D}',2,true,false,'LIBRE','LIMPIA',1);
            INSERT INTO website.policies VALUES('race-operation',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp());
            INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('race-operation',1,'Sintético','Sintético');
            INSERT INTO billing.base_rates(id,type_id,amount,effective_at,version) VALUES(gen_random_uuid(),'{type:D}',100,clock_timestamp(),1);
            INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
            SELECT '{checkinReservation:D}','{checkinReservation:N}','{r3:D}',NULL,'{reception:D}','PRESENCIAL','PENDIENTE',daterange((clock_timestamp() AT TIME ZONE 'America/Lima')::date,(clock_timestamp() AT TIME ZONE 'America/Lima')::date+1,'[)'),1,100,'PEN','race-operation',1,t,t+interval '15 minutes',1 FROM (SELECT clock_timestamp() AS t) q;
            INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) SELECT id,room_id,period,status FROM reservations.reservations WHERE id='{checkinReservation:D}';
            INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at) VALUES(gen_random_uuid(),'{checkinReservation:D}',1,NULL,'PENDIENTE',clock_timestamp());
            INSERT INTO billing.payment_attempts(id,reservation_id,amount,currency,status,scenario,recorded_at,recorded_by) VALUES(gen_random_uuid(),'{checkinReservation:D}',100,'PEN','APROBADO','STANDARD_DEMO',clock_timestamp(),'{reception:D}');
            UPDATE reservations.reservations SET status='CONFIRMADA',version=version+1 WHERE id='{checkinReservation:D}';
            INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at) VALUES(gen_random_uuid(),'{checkinReservation:D}',2,'PENDIENTE','CONFIRMADA',clock_timestamp());
            """);
        using var rsa=RSA.Create(2048);var csr=new CertificateRequest("CN=localhost",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        using var cert=csr.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2),DateTimeOffset.UtcNow.AddHours(1));
        var dir=Directory.CreateTempSubdirectory("hv-operations-race-");var ring=Directory.CreateDirectory(Path.Combine(dir.FullName,"keys")).FullName;var pfx=Path.Combine(dir.FullName,"temporary.pfx");
        System.Diagnostics.Process? host=null;var clients=new List<HttpClient>();
        try
        {
            await File.WriteAllBytesAsync(pfx,cert.Export(X509ContentType.Pfx,password));var port=FreePort();host=StartHost(port,pfx,password,ring,db,academicDemo:true);
            for(var i=0;i<3;i++)clients.Add(new HttpClient(new HttpClientHandler{ServerCertificateCustomValidationCallback=(_,c,_,_)=>c?.GetCertHashString()==cert.GetCertHashString()}){BaseAddress=new Uri($"https://127.0.0.1:{port}/api/v1/")});
            await WaitReady(clients[0],port,host);
            async Task<string> Token(HttpClient c)=>(await c.GetFromJsonAsync<JsonElement>("auth/csrf")).GetProperty("requestToken").GetString()!;
            async Task<HttpResponseMessage> Post(HttpClient c,string path,object body,bool key=true)
            {
                using var req=new HttpRequestMessage(HttpMethod.Post,path){Content=JsonContent.Create(body)};req.Headers.Add("X-CSRF-TOKEN",await Token(c));if(key)req.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString("D"));return await c.SendAsync(req);
            }
            foreach(var (client,email) in clients.Zip(new[]{"admin@example.test","race-reception@example.test","race-admin@example.test"}))
                Assert.Equal(HttpStatusCode.OK,(await Post(client,"auth/login",new {email,password},false)).StatusCode);
            var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow,TimeZoneInfo.FindSystemTimeZoneById("America/Lima")).DateTime);
            async Task<(HttpResponseMessage First,HttpResponseMessage Second)> Race(Guid room,Func<Task<HttpResponseMessage>> first,Func<Task<HttpResponseMessage>> second)
            {
                await using var locker=new NpgsqlConnection(db);await locker.OpenAsync();await using var tx=await locker.BeginTransactionAsync();
                await using(var cmd=new NpgsqlCommand($"SELECT id FROM rooms.rooms WHERE id='{room:D}' FOR UPDATE",locker,tx))await cmd.ExecuteScalarAsync();
                var a=first();var b=second();var observed=false;
                for(var i=0;i<60;i++){if((long)(await Scalar("SELECT count(*) FROM pg_stat_activity WHERE datname=current_database() AND cardinality(pg_blocking_pids(pid))>0"))!>=2){observed=true;break;}await Task.Delay(20);}
                Assert.True(observed,"No se observó contención de ambas operaciones en PostgreSQL.");await tx.CommitAsync();
                return(await a,await b);
            }
            async Task<object> ReservationBody(HttpClient c,Guid room,DateOnly day)
            {
                var quote=await c.GetFromJsonAsync<JsonElement>($"operations/quote?roomId={room:D}&arrival={day:yyyy-MM-dd}&departure={day.AddDays(1):yyyy-MM-dd}&guests=1");
                return new {roomId=room,arrival=day,departure=day.AddDays(1),guests=1,quoteToken=quote.GetProperty("quoteToken").GetString(),guestName="Visitante sintético",contact=new {email="visitor@example.test",phone=(string?)null},channel="PRESENCIAL",contactName="Contacto sintético"};
            }
            var day1=today.AddDays(5);var body1=await ReservationBody(clients[1],r1,day1);
            var pair1=await Race(r1,()=>Post(clients[0],$"admin/rooms/{r1:D}/maintenance",new {startDate=day1,endDate=day1.AddDays(1),reason="Sintético"}),()=>Post(clients[1],"operations/reservations",body1));
            Assert.True((pair1.First.StatusCode==HttpStatusCode.Created && pair1.Second.StatusCode==HttpStatusCode.Conflict) || (pair1.First.StatusCode==HttpStatusCode.Conflict && pair1.Second.StatusCode==HttpStatusCode.Created));
            var day2=today.AddDays(8);var body2=await ReservationBody(clients[1],r2,day2);
            var pair2=await Race(r2,()=>Post(clients[0],$"operations/rooms/{r2:D}/incidents",new {taskId=(Guid?)null,severity="CRITICA",description="Sintético"}),()=>Post(clients[1],"operations/reservations",body2));
            Assert.Equal(HttpStatusCode.Created,pair2.First.StatusCode);Assert.True(pair2.Second.StatusCode is HttpStatusCode.Created or HttpStatusCode.Conflict);
            var incident=(await pair2.First.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
            if(pair2.Second.StatusCode==HttpStatusCode.Created)
            {
                var id=(await pair2.Second.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
                Assert.Equal(1L,await Scalar($"SELECT count(*) FROM rooms.incident_reservation_impacts WHERE incident_id='{incident:D}' AND reservation_id='{id:D}'"));
                Assert.Equal("PENDIENTE",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{id:D}'"));
            }
            else Assert.Equal(0L,await Scalar($"SELECT count(*) FROM reservations.reservations WHERE room_id='{r2:D}'"));
            var day4=today.AddDays(12);var body4=await ReservationBody(clients[1],r4,day4);
            Assert.Equal(HttpStatusCode.Created,(await Post(clients[0],$"operations/rooms/{r4:D}/incidents",new {taskId=(Guid?)null,severity="CRITICA",description="Bloqueo primero"})).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict,(await Post(clients[1],"operations/reservations",body4)).StatusCode);
            Assert.Equal(0L,await Scalar($"SELECT count(*) FROM reservations.reservations WHERE room_id='{r4:D}'"));
            var day5=today.AddDays(15);var body5=await ReservationBody(clients[1],r5,day5);
            var prior=await Post(clients[1],"operations/reservations",body5);Assert.Equal(HttpStatusCode.Created,prior.StatusCode);
            var priorId=(await prior.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
            var later=await Post(clients[0],$"operations/rooms/{r5:D}/incidents",new {taskId=(Guid?)null,severity="CRITICA",description="Reserva primero"});Assert.Equal(HttpStatusCode.Created,later.StatusCode);
            var laterId=(await later.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM rooms.incident_reservation_impacts WHERE incident_id='{laterId:D}' AND reservation_id='{priorId:D}'"));
            Assert.Equal("PENDIENTE",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{priorId:D}'"));
            var pair3=await Race(r3,()=>Post(clients[0],$"operations/reservations/{checkinReservation:D}/check-in",new {identityVerified=true}),()=>Post(clients[1],$"operations/rooms/{r3:D}/incidents",new {taskId=(Guid?)null,severity="CRITICA",description="Sintético"}));
            Assert.Equal(HttpStatusCode.Created,pair3.Second.StatusCode);
            if(TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow,TimeZoneInfo.FindSystemTimeZoneById("America/Lima")).DateTime)>=new TimeOnly(14,0))
                Assert.True(pair3.First.StatusCode is HttpStatusCode.OK or HttpStatusCode.Conflict);
            else Assert.Equal(HttpStatusCode.Conflict,pair3.First.StatusCode);
            Assert.Equal(0L,await Scalar($"SELECT count(*) FROM reservations.stays s JOIN rooms.incidents i ON i.room_id=s.room_id WHERE s.reservation_id='{checkinReservation:D}' AND s.checked_in_at>i.created_at"));
            var second=await Post(clients[0],$"operations/rooms/{r2:D}/incidents",new {taskId=(Guid?)null,severity="CRITICA",description="Segundo bloqueo"});Assert.Equal(HttpStatusCode.Created,second.StatusCode);
            var incident2=(await second.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
            var resolved=await Race(r2,()=>Post(clients[0],$"admin/incidents/{incident:D}/resolve",new {verified=true,reason="Inspección"}),()=>Post(clients[2],$"admin/incidents/{incident2:D}/resolve",new {verified=true,reason="Inspección"}));
            Assert.Equal(HttpStatusCode.OK,resolved.First.StatusCode);Assert.Equal(HttpStatusCode.OK,resolved.Second.StatusCode);
            Assert.Equal(0L,await Scalar($"SELECT count(*) FROM rooms.operational_blocks WHERE room_id='{r2:D}' AND closed_at IS NULL"));
            Assert.Equal(0L,await Scalar("SELECT count(*) FROM rooms.operational_blocks b JOIN reservations.room_allocations a ON a.room_id=b.room_id AND a.active AND a.period && daterange(b.start_date,b.end_date,'[)') JOIN reservations.reservations r ON r.id=a.reservation_id WHERE b.kind='PLANIFICADO' AND b.closed_at IS NULL AND (r.status<>'PENDIENTE' OR r.expires_at>clock_timestamp())"));
        }
        finally {foreach(var client in clients)client.Dispose();Stop(host);try{dir.Delete(true);}catch(IOException){}catch(UnauthorizedAccessException){}}
    }
}
