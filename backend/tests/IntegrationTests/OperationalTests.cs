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
    public async Task Operational_blocks_and_incidents_use_the_normal_host_and_preserve_existing_reservations()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await IdentityMigrationTests.MigrateWithHostAsync(db);
        var password=Guid.NewGuid().ToString("N");await InitialAdministratorTests.RunBootstrap(db,password);
        await using var sql=new NpgsqlConnection(db);await sql.OpenAsync();
        async Task<object?> Scalar(string query){await using var cmd=new NpgsqlCommand(query,sql);return await cmd.ExecuteScalarAsync();}
        var admin=(Guid)(await Scalar("SELECT id FROM identity.users WHERE normalized_email='ADMIN@EXAMPLE.TEST'"))!;
        var type=Guid.NewGuid();var room=Guid.NewGuid();var free=Guid.NewGuid();var reservation=Guid.NewGuid();var expired=Guid.NewGuid();
        await Scalar($"""
            INSERT INTO rooms.room_types(id,name,normalized_name,description,capacity,active,version) VALUES('{type:D}','Operación','OPERACION','Sintético',2,true,1);
            INSERT INTO rooms.rooms(id,number,normalized_number,type_id,capacity,active,published,occupancy,cleaning,version) VALUES
              ('{room:D}','O1','O1','{type:D}',2,true,false,'LIBRE','LIMPIA',1),('{free:D}','O2','O2','{type:D}',2,true,false,'LIBRE','LIMPIA',1);
            INSERT INTO website.policies VALUES('operation-fixture',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp());
            INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('operation-fixture',1,'Sintético','Sintético');
            INSERT INTO billing.base_rates(id,type_id,amount,effective_at,version) VALUES(gen_random_uuid(),'{type:D}',100,clock_timestamp(),1);
            INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
            SELECT '{reservation:D}','{reservation:N}','{room:D}',NULL,'{admin:D}','PRESENCIAL','PENDIENTE',daterange((clock_timestamp() AT TIME ZONE 'America/Lima')::date,(clock_timestamp() AT TIME ZONE 'America/Lima')::date+2,'[)'),1,123.45,'PEN','operation-fixture',1,t,t+interval '15 minutes',1 FROM (SELECT clock_timestamp() AS t) q;
            INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) SELECT id,room_id,period,status FROM reservations.reservations WHERE id='{reservation:D}';
            INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at) VALUES(gen_random_uuid(),'{reservation:D}',1,NULL,'PENDIENTE',clock_timestamp());
            INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
            SELECT '{expired:D}','{expired:N}','{free:D}',NULL,'{admin:D}','PRESENCIAL','PENDIENTE',daterange((clock_timestamp() AT TIME ZONE 'America/Lima')::date,(clock_timestamp() AT TIME ZONE 'America/Lima')::date+1,'[)'),1,123.45,'PEN','operation-fixture',1,t,t+interval '15 minutes',1 FROM (SELECT clock_timestamp()-interval '16 minutes' AS t) q;
            INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) SELECT id,room_id,period,status FROM reservations.reservations WHERE id='{expired:D}';
            INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at) VALUES(gen_random_uuid(),'{expired:D}',1,NULL,'PENDIENTE',clock_timestamp()-interval '16 minutes');
            """);
        using var rsa=RSA.Create(2048);var csr=new CertificateRequest("CN=localhost",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        using var cert=csr.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2),DateTimeOffset.UtcNow.AddHours(1));
        var dir=Directory.CreateTempSubdirectory("hv-operations-");var ring=Directory.CreateDirectory(Path.Combine(dir.FullName,"keys")).FullName;var pfx=Path.Combine(dir.FullName,"temporary.pfx");
        System.Diagnostics.Process? host=null;
        try
        {
            await File.WriteAllBytesAsync(pfx,cert.Export(X509ContentType.Pfx,password));var port=FreePort();host=StartHost(port,pfx,password,ring,db,academicDemo:true);
            using var handler=new HttpClientHandler{ServerCertificateCustomValidationCallback=(_,c,_,_)=>c?.GetCertHashString()==cert.GetCertHashString()};
            using var client=new HttpClient(handler){BaseAddress=new Uri($"https://127.0.0.1:{port}/api/v1/")};await WaitReady(client,port,host);
            async Task<string> Token()=>(await client.GetFromJsonAsync<JsonElement>("auth/csrf")).GetProperty("requestToken").GetString()!;
            async Task<(HttpStatusCode Status,JsonElement Body)> Post(string path,object body,Guid key,bool csrf=true)
            {
                using var request=new HttpRequestMessage(HttpMethod.Post,path){Content=JsonContent.Create(body)};request.Headers.Add("Idempotency-Key",key.ToString("D"));if(csrf)request.Headers.Add("X-CSRF-TOKEN",await Token());
                using var response=await client.SendAsync(request);var json=response.IsSuccessStatusCode?await response.Content.ReadFromJsonAsync<JsonElement>():default;return(response.StatusCode,json);
            }
            using(var login=new HttpRequestMessage(HttpMethod.Post,"auth/login"){Content=JsonContent.Create(new {email="admin@example.test",password})})
            {login.Headers.Add("X-CSRF-TOKEN",await Token());Assert.Equal(HttpStatusCode.OK,(await client.SendAsync(login)).StatusCode);}
            var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow,TimeZoneInfo.FindSystemTimeZoneById("America/Lima")).DateTime);
            Assert.Equal(HttpStatusCode.NotFound,(await Post($"operations/rooms/{Guid.NewGuid():D}/incidents",new {taskId=(Guid?)null,severity="NORMAL",description="Sintético"},Guid.NewGuid())).Status);
            var rejected=await Post($"admin/rooms/{room:D}/maintenance",new {startDate=today,endDate=today.AddDays(1),reason="Sintético"},Guid.NewGuid());Assert.Equal(HttpStatusCode.Conflict,rejected.Status);
            var maintenanceExpiry=Guid.NewGuid();
            await Scalar($"""
                INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
                SELECT '{maintenanceExpiry:D}','{maintenanceExpiry:N}','{free:D}',NULL,'{admin:D}','PRESENCIAL','PENDIENTE',daterange((clock_timestamp() AT TIME ZONE 'America/Lima')::date+20,(clock_timestamp() AT TIME ZONE 'America/Lima')::date+21,'[)'),1,123.45,'PEN','operation-fixture',1,t,t+interval '15 minutes',1 FROM (SELECT clock_timestamp()-interval '16 minutes' AS t) q;
                INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) SELECT id,room_id,period,status FROM reservations.reservations WHERE id='{maintenanceExpiry:D}';
                INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at) VALUES(gen_random_uuid(),'{maintenanceExpiry:D}',1,NULL,'PENDIENTE',clock_timestamp()-interval '16 minutes');
                """);
            var plan=await Post($"admin/rooms/{free:D}/maintenance",new {startDate=today,endDate=today.AddDays(1),reason="Sintético"},Guid.NewGuid());Assert.Equal(HttpStatusCode.Created,plan.Status);
            Assert.Equal("EXPIRADA",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{maintenanceExpiry:D}'"));
            for(var i=0;i<100 && (long)(await Scalar($"SELECT count(*) FROM notifications.notifications WHERE resource_id='{maintenanceExpiry:D}' AND recipient_id='{admin:D}' AND kind='RESERVATION_EXPIRED'"))! == 0;i++) await Task.Delay(200);
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM notifications.notifications WHERE resource_id='{maintenanceExpiry:D}' AND recipient_id='{admin:D}' AND kind='RESERVATION_EXPIRED'"));
            Assert.Equal("EXPIRADA",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{expired:D}'"));
            Assert.Equal(false,await Scalar($"SELECT active FROM reservations.room_allocations WHERE reservation_id='{expired:D}'"));
            var block=plan.Body.GetProperty("id").GetGuid();
            var invalidIncident=Guid.NewGuid();
            await Assert.ThrowsAsync<PostgresException>(()=>Scalar($"INSERT INTO rooms.incidents(id,room_id,severity,description,status,created_at,created_by,block_id,version) VALUES('{invalidIncident:D}','{free:D}','CRITICA','Sintético','ABIERTA',clock_timestamp(),'{admin:D}','{block:D}',1)"));
            var rooms=await client.GetFromJsonAsync<JsonElement>("admin/rooms");
            Assert.Equal("MANTENIMIENTO",rooms.GetProperty("items").EnumerateArray().Single(x=>x.GetProperty("id").GetGuid()==free).GetProperty("operability").GetString());
            using(var deactivate=new HttpRequestMessage(HttpMethod.Patch,$"admin/rooms/{free:D}"){Content=JsonContent.Create(new {active=false,version=2})})
            {
                deactivate.Headers.Add("X-CSRF-TOKEN",await Token());Assert.Equal(HttpStatusCode.Conflict,(await client.SendAsync(deactivate)).StatusCode);
            }
            var closed=await Post($"admin/maintenance/{block:D}/close",new {verified=true,reason="Inspección sintética"},Guid.NewGuid());Assert.Equal(HttpStatusCode.OK,closed.Status);
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM rooms.operational_blocks WHERE id='{block:D}' AND closed_at IS NOT NULL"));
            var overnight=await Post($"admin/rooms/{free:D}/maintenance",new {startDate=today,endDate=today.AddDays(2),reason="Trabajo nocturno"},Guid.NewGuid());Assert.Equal(HttpStatusCode.Created,overnight.Status);
            var overnightId=overnight.Body.GetProperty("id").GetGuid();var future=$"operations/availability?arrival={today.AddDays(1):yyyy-MM-dd}&departure={today.AddDays(2):yyyy-MM-dd}&guests=1";
            var blockedAvailability=await client.GetFromJsonAsync<JsonElement>(future);
            Assert.DoesNotContain(blockedAvailability.GetProperty("items").EnumerateArray(),x=>x.GetProperty("room").GetProperty("id").GetGuid()==free);
            Assert.Equal(HttpStatusCode.OK,(await Post($"admin/maintenance/{overnightId:D}/close",new {verified=true,reason="Inspección"},Guid.NewGuid())).Status);
            var restoredAvailability=await client.GetFromJsonAsync<JsonElement>(future);
            Assert.Contains(restoredAvailability.GetProperty("items").EnumerateArray(),x=>x.GetProperty("room").GetProperty("id").GetGuid()==free);
            using(var deactivate=new HttpRequestMessage(HttpMethod.Patch,$"admin/rooms/{free:D}"){Content=JsonContent.Create(new {active=false,version=5})})
            {
                deactivate.Headers.Add("X-CSRF-TOKEN",await Token());Assert.Equal(HttpStatusCode.OK,(await client.SendAsync(deactivate)).StatusCode);
            }
            var noCsrf=await Post($"operations/rooms/{room:D}/incidents",new {taskId=(Guid?)null,severity="CRITICA",description="Incidencia sintética"},Guid.NewGuid(),false);Assert.Equal(HttpStatusCode.BadRequest,noCsrf.Status);
            await Scalar("CREATE FUNCTION reporting.fail_operational_test() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'synthetic'; END $$; CREATE TRIGGER fail_operational_test BEFORE INSERT ON reporting.audit_entries FOR EACH ROW EXECUTE FUNCTION reporting.fail_operational_test()");
            Assert.Equal(HttpStatusCode.ServiceUnavailable,(await Post($"operations/rooms/{room:D}/incidents",new {taskId=(Guid?)null,severity="CRITICA",description="Rollback sintético"},Guid.NewGuid())).Status);
            Assert.Equal(0L,await Scalar($"SELECT count(*) FROM rooms.incidents WHERE room_id='{room:D}'"));
            Assert.Equal(0L,await Scalar($"SELECT count(*) FROM rooms.operational_blocks WHERE room_id='{room:D}'"));
            Assert.Equal(0L,await Scalar($"SELECT count(*) FROM rooms.incident_reservation_impacts WHERE reservation_id='{reservation:D}'"));
            await Scalar("DROP TRIGGER fail_operational_test ON reporting.audit_entries");
            var incidentKey=Guid.NewGuid();var incident=await Post($"operations/rooms/{room:D}/incidents",new {taskId=(Guid?)null,severity="CRITICA",description="Incidencia sintética"},incidentKey);Assert.Equal(HttpStatusCode.Created,incident.Status);
            var incidentId=incident.Body.GetProperty("id").GetGuid();
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM rooms.incident_reservation_impacts WHERE incident_id='{incidentId:D}' AND reservation_id='{reservation:D}'"));
            Assert.Equal("PENDIENTE",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{reservation:D}'"));
            var retry=await Post($"operations/rooms/{room:D}/incidents",new {taskId=(Guid?)null,severity="CRITICA",description="Incidencia sintética"},incidentKey);Assert.Equal(HttpStatusCode.Created,retry.Status);Assert.Equal(incidentId,retry.Body.GetProperty("id").GetGuid());
            var paid=await Post($"reservations/{reservation:D}/payments",new {scenario="STANDARD_DEMO"},Guid.NewGuid());Assert.Equal(HttpStatusCode.Created,paid.Status);
            Assert.Equal("CONFIRMADA",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{reservation:D}'"));
            var checkin=await Post($"operations/reservations/{reservation:D}/check-in",new {identityVerified=true},Guid.NewGuid());Assert.Equal(HttpStatusCode.Conflict,checkin.Status);
            var criticalCancel=await Post($"admin/reservations/{reservation:D}/critical-cancellation",new {incidentId,reason="Incidencia sintética"},Guid.NewGuid());Assert.Equal(HttpStatusCode.OK,criticalCancel.Status);
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM billing.payment_reversals WHERE reservation_id='{reservation:D}'"));
            var second=await Post($"operations/rooms/{room:D}/incidents",new {taskId=(Guid?)null,severity="CRITICA",description="Otra incidencia"},Guid.NewGuid());Assert.Equal(HttpStatusCode.Created,second.Status);
            var secondId=second.Body.GetProperty("id").GetGuid();
            var firstClose=await Post($"admin/incidents/{incidentId:D}/resolve",new {verified=true,reason="Inspección"},Guid.NewGuid());Assert.Equal(HttpStatusCode.OK,firstClose.Status);
            rooms=await client.GetFromJsonAsync<JsonElement>("admin/rooms");Assert.Equal("FUERA_DE_SERVICIO",rooms.GetProperty("items").EnumerateArray().Single(x=>x.GetProperty("id").GetGuid()==room).GetProperty("operability").GetString());
            Assert.Equal(HttpStatusCode.OK,(await Post($"admin/incidents/{secondId:D}/resolve",new {verified=true,reason="Inspección"},Guid.NewGuid())).Status);
            rooms=await client.GetFromJsonAsync<JsonElement>("admin/rooms");Assert.Equal("OPERATIVA",rooms.GetProperty("items").EnumerateArray().Single(x=>x.GetProperty("id").GetGuid()==room).GetProperty("operability").GetString());
            Assert.Equal(2L,await Scalar($"SELECT count(*) FROM rooms.incidents WHERE room_id='{room:D}' AND status='RESUELTA'"));
            Assert.Equal(0L,await Scalar($"SELECT count(*) FROM rooms.operational_blocks WHERE room_id='{room:D}' AND closed_at IS NULL"));
        }
        finally{Stop(host);try{dir.Delete(true);}catch(IOException){}catch(UnauthorizedAccessException){}}
    }
}
