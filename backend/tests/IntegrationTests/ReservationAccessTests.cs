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
    [Fact] public async Task ReservationAccess_ownership_and_missing_operational_dependency_fail_closed()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await IdentityMigrationTests.MigrateWithHostAsync(db);
        var password=Guid.NewGuid().ToString("N");await InitialAdministratorTests.RunBootstrap(db,password);
        await using var sql=new NpgsqlConnection(db);await sql.OpenAsync();
        async Task<object?> Scalar(string query){await using var cmd=new NpgsqlCommand(query,sql);return await cmd.ExecuteScalarAsync();}
        using var rsa=RSA.Create(2048);var csr=new CertificateRequest("CN=localhost",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        using var cert=csr.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2),DateTimeOffset.UtcNow.AddHours(1));
        var dir=Directory.CreateTempSubdirectory("hv-access-");var ring=Directory.CreateDirectory(Path.Combine(dir.FullName,"keys")).FullName;var pfx=Path.Combine(dir.FullName,"temporary.pfx");
        System.Diagnostics.Process? host=null;
        try
        {
            await File.WriteAllBytesAsync(pfx,cert.Export(X509ContentType.Pfx,password));var port=FreePort();host=StartHost(port,pfx,password,ring,db);
            using var handler=new HttpClientHandler{ServerCertificateCustomValidationCallback=(_,c,_,_)=>c?.GetCertHashString()==cert.GetCertHashString()};
            using var client=new HttpClient(handler){BaseAddress=new Uri($"https://127.0.0.1:{port}/api/v1/")};await WaitReady(client,port,host);
            async Task<JsonElement> Get(string path)=>await client.GetFromJsonAsync<JsonElement>(path);
            async Task<string> Token()=>(await Get("auth/csrf")).GetProperty("requestToken").GetString()!;
            async Task<JsonElement> Send(HttpMethod method,string path,object body,string token,int status)
            {
                using var message=new HttpRequestMessage(method,path){Content=JsonContent.Create(body)};message.Headers.Add("X-CSRF-TOKEN",token);
                using var response=await client.SendAsync(message);Assert.True((int)response.StatusCode==status,$"{path} expected {status}, got {(int)response.StatusCode}");
                return status is 200 or 201?await response.Content.ReadFromJsonAsync<JsonElement>():default;
            }
            Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync("reservations")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync($"reservations/{Guid.NewGuid():D}/payments")).StatusCode);
            using(var anonymous=new HttpRequestMessage(HttpMethod.Post,"reservations"){Content=JsonContent.Create(new {})})
            {
                anonymous.Headers.Add("X-CSRF-TOKEN",await Token());anonymous.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString("D"));
                Assert.Equal(HttpStatusCode.Unauthorized,(await client.SendAsync(anonymous)).StatusCode);
            }
            await Send(HttpMethod.Post,"auth/register",new {name="Cliente A",email="a@example.test",password},await Token(),201);
            await Send(HttpMethod.Post,"auth/login",new {email="a@example.test",password},await Token(),200);
            var actor=(Guid)(await Scalar("SELECT id FROM identity.users WHERE normalized_email='A@EXAMPLE.TEST'"))!;
            var admin=(Guid)(await Scalar("SELECT id FROM identity.users WHERE normalized_email='ADMIN@EXAMPLE.TEST'"))!;
            var type=Guid.NewGuid();var room=Guid.NewGuid();var own=Guid.NewGuid();var other=Guid.NewGuid();
            await Scalar($"""
                INSERT INTO rooms.room_types(id,name,normalized_name,description,capacity,active,version) VALUES('{type:D}','Demo','DEMO','Sintético',2,true,1);
                INSERT INTO rooms.rooms(id,number,normalized_number,type_id,capacity,active,published,occupancy,cleaning,version) VALUES('{room:D}','1','1','{type:D}',2,true,true,'LIBRE','LIMPIA',1);
                INSERT INTO website.policies VALUES('access-fixture',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp());
                INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('access-fixture',1,'Texto sintético','Condiciones sintéticas');
                INSERT INTO billing.base_rates(id,type_id,amount,effective_at,version) VALUES(gen_random_uuid(),'{type:D}',100,clock_timestamp(),1);
                INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
                VALUES('{own:D}','OWN','{room:D}','{actor:D}','{actor:D}','WEB','PENDIENTE',daterange(CURRENT_DATE+30,CURRENT_DATE+31,'[)'),1,100,'PEN','access-fixture',1,statement_timestamp(),statement_timestamp()+interval '15 minutes',1),
                      ('{other:D}','OTHER','{room:D}',NULL,'{admin:D}','PRESENCIAL','PENDIENTE',daterange(CURRENT_DATE+33,CURRENT_DATE+34,'[)'),1,100,'PEN','access-fixture',1,statement_timestamp(),statement_timestamp()+interval '15 minutes',1);
                INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) SELECT id,room_id,period,status FROM reservations.reservations;
                """);
            var list=await Get("reservations");Assert.Single(list.GetProperty("items").EnumerateArray());Assert.Equal(own,list.GetProperty("items")[0].GetProperty("id").GetGuid());
            Assert.Equal(own,(await Get($"reservations/{own:D}")).GetProperty("id").GetGuid());
            Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync($"reservations/{other:D}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync($"reservations/{other:D}/payments")).StatusCode);
            using(var paymentWithoutCsrf=new HttpRequestMessage(HttpMethod.Post,$"reservations/{own:D}/payments"){Content=JsonContent.Create(new {scenario="STANDARD_DEMO"})})
            {
                paymentWithoutCsrf.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString("D"));
                Assert.Equal(HttpStatusCode.BadRequest,(await client.SendAsync(paymentWithoutCsrf)).StatusCode);
            }
            using(var paymentDemoDisabled=new HttpRequestMessage(HttpMethod.Post,$"reservations/{own:D}/payments"){Content=JsonContent.Create(new {scenario="STANDARD_DEMO"})})
            {
                paymentDemoDisabled.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString("D"));paymentDemoDisabled.Headers.Add("X-CSRF-TOKEN",await Token());
                Assert.Equal(HttpStatusCode.ServiceUnavailable,(await client.SendAsync(paymentDemoDisabled)).StatusCode);
            }
            Stop(host);host=null;host=StartHost(port,pfx,password,ring,db,academicDemo:true);await WaitReady(client,port,host);
            using(var paymentEnabled=new HttpRequestMessage(HttpMethod.Post,$"reservations/{own:D}/payments"){Content=JsonContent.Create(new {scenario="STANDARD_DEMO"})})
            {
                paymentEnabled.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString("D"));paymentEnabled.Headers.Add("X-CSRF-TOKEN",await Token());
                Assert.Equal(HttpStatusCode.Created,(await client.SendAsync(paymentEnabled)).StatusCode);
            }
            var day=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow,TimeZoneInfo.FindSystemTimeZoneById("America/Lima")).DateTime).AddDays(60);
            var query=$"?roomId={room:D}&arrival={day:yyyy-MM-dd}&departure={day.AddDays(1):yyyy-MM-dd}&guests=1";
            var quote=await Get("public/quote"+query);var token=await Token();
            using(var forged=new HttpRequestMessage(HttpMethod.Post,"reservations") {Content=JsonContent.Create(new {roomId=room,arrival=day,departure=day.AddDays(1),guests=1,quoteToken=quote.GetProperty("quoteToken").GetString(),guestName="Visitante",ownerId=admin,contact=new {email="synthetic@example.test",phone=(string?)null}})})
            {
                forged.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString("D"));forged.Headers.Add("X-CSRF-TOKEN",token);
                Assert.Equal(HttpStatusCode.BadRequest,(await client.SendAsync(forged)).StatusCode);
            }
            using var request=new HttpRequestMessage(HttpMethod.Post,"reservations") {Content=JsonContent.Create(new {roomId=room,arrival=day,departure=day.AddDays(1),guests=1,quoteToken=quote.GetProperty("quoteToken").GetString(),guestName="Visitante",contact=new {email="synthetic@example.test",phone=(string?)null}})};
            request.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString("D"));request.Headers.Add("X-CSRF-TOKEN",token);
            Assert.Equal(HttpStatusCode.ServiceUnavailable,(await client.SendAsync(request)).StatusCode);
            Assert.Equal(HttpStatusCode.ServiceUnavailable,(await client.GetAsync($"public/availability?arrival={day:yyyy-MM-dd}&departure={day.AddDays(1):yyyy-MM-dd}&guests=1")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden,(await client.GetAsync($"operations/availability?arrival={day:yyyy-MM-dd}&departure={day.AddDays(1):yyyy-MM-dd}&guests=1")).StatusCode);
            using(var forbidden=new HttpRequestMessage(HttpMethod.Post,"operations/reservations"){Content=JsonContent.Create(new {})})
            {
                forbidden.Headers.Add("X-CSRF-TOKEN",await Token());forbidden.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString("D"));
                Assert.Equal(HttpStatusCode.Forbidden,(await client.SendAsync(forbidden)).StatusCode);
            }
            await Send(HttpMethod.Post,"auth/logout",new {},await Token(),204);
            var housekeeper=Guid.NewGuid();
            await Scalar($"""
                INSERT INTO identity.users(id,name,active,role_version,version,created_at,user_name,normalized_user_name,email,normalized_email,email_confirmed,password_hash,security_stamp,concurrency_stamp,phone_number_confirmed,two_factor_enabled,lockout_enabled,access_failed_count)
                SELECT '{housekeeper:D}','Limpieza sintética',true,1,1,clock_timestamp(),'clean@example.test','CLEAN@EXAMPLE.TEST','clean@example.test','CLEAN@EXAMPLE.TEST',false,password_hash,gen_random_uuid()::text,gen_random_uuid()::text,false,false,false,0 FROM identity.users WHERE id='{actor:D}';
                INSERT INTO identity.user_roles(user_id,role_id) SELECT '{housekeeper:D}',id FROM identity.roles WHERE name='HOUSEKEEPING';
                """);
            await Send(HttpMethod.Post,"auth/login",new {email="clean@example.test",password},await Token(),200);
            Assert.Equal(HttpStatusCode.Forbidden,(await client.GetAsync($"reservations/{own:D}/payments")).StatusCode);
            using(var forbiddenCancel=new HttpRequestMessage(HttpMethod.Post,$"reservations/{own:D}/cancel"){Content=JsonContent.Create(new {confirmed=true,reason="Sintético"})})
            {
                forbiddenCancel.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString("D"));forbiddenCancel.Headers.Add("X-CSRF-TOKEN",await Token());
                Assert.Equal(HttpStatusCode.Forbidden,(await client.SendAsync(forbiddenCancel)).StatusCode);
            }
            await Send(HttpMethod.Post,"auth/logout",new {},await Token(),204);
            await Send(HttpMethod.Post,"auth/login",new {email="admin@example.test",password},await Token(),200);
            using(var unavailableCritical=new HttpRequestMessage(HttpMethod.Post,$"admin/reservations/{own:D}/critical-cancellation"){Content=JsonContent.Create(new {incidentId=Guid.NewGuid(),reason="Sintético"})})
            {
                unavailableCritical.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString("D"));unavailableCritical.Headers.Add("X-CSRF-TOKEN",await Token());
                Assert.Equal(HttpStatusCode.ServiceUnavailable,(await client.SendAsync(unavailableCritical)).StatusCode);
            }
            await Scalar($"UPDATE rooms.rooms SET published=false WHERE id='{room:D}'");
            await Send(HttpMethod.Patch,$"admin/rooms/{room:D}",new {active=false,version=1},await Token(),409);
        }
        finally{Stop(host);dir.Delete(true);}
    }
}
