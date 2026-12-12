using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Npgsql;
using SkiaSharp;
using Testcontainers.PostgreSql;
using Xunit;

namespace Hv.IntegrationTests;
public sealed partial class HttpsCsrfTests
{
    [Fact]
    public async Task Normal_host_room_reservation_stay_cleaning_and_operational_block()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await IdentityMigrationTests.MigrateWithHostAsync(db);
        var password=Guid.NewGuid().ToString("N");await InitialAdministratorTests.RunBootstrap(db,password);
        await using var sql=new NpgsqlConnection(db);await sql.OpenAsync();
        async Task<object?> Scalar(string query){await using var cmd=new NpgsqlCommand(query,sql);return await cmd.ExecuteScalarAsync();}
        await Scalar("INSERT INTO website.policies VALUES('journey-fixture',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp()); INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('journey-fixture',1,'Contenido sintético','Condiciones sintéticas')");
        using var rsa=RSA.Create(2048);var csr=new CertificateRequest("CN=localhost",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        using var cert=csr.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2),DateTimeOffset.UtcNow.AddHours(1));
        var dir=Directory.CreateTempSubdirectory("hv-journey-");var ring=Directory.CreateDirectory(Path.Combine(dir.FullName,"keys")).FullName;var media=Directory.CreateDirectory(Path.Combine(dir.FullName,"media")).FullName;var pfx=Path.Combine(dir.FullName,"temporary.pfx");
        System.Diagnostics.Process? host=null;
        try
        {
            await File.WriteAllBytesAsync(pfx,cert.Export(X509ContentType.Pfx,password));var port=FreePort();host=StartHost(port,pfx,password,ring,db,media,true);
            using var handler=new HttpClientHandler{ServerCertificateCustomValidationCallback=(_,c,_,_)=>c?.GetCertHashString()==cert.GetCertHashString()};
            using var client=new HttpClient(handler){BaseAddress=new Uri($"https://127.0.0.1:{port}/api/v1/")};await WaitReady(client,port,host);
            async Task<JsonElement> Get(string path)=>await client.GetFromJsonAsync<JsonElement>(path);
            async Task<string> Token()=>(await Get("auth/csrf")).GetProperty("requestToken").GetString()!;
            async Task<(HttpStatusCode Status,JsonElement Body)> Send(HttpMethod method,string path,object body,bool key=false)
            {
                using var request=new HttpRequestMessage(method,path){Content=JsonContent.Create(body)};request.Headers.Add("X-CSRF-TOKEN",await Token());if(key)request.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString("D"));
                using var response=await client.SendAsync(request);return(response.StatusCode,response.IsSuccessStatusCode && response.StatusCode!=HttpStatusCode.NoContent?await response.Content.ReadFromJsonAsync<JsonElement>():default);
            }
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Post,"auth/login",new {email="admin@example.test",password})).Status);
            var type=(await Send(HttpMethod.Post,"admin/room-types",new {name="Viaje",description="Habitación sintética",capacity=2})).Body.GetProperty("id").GetGuid();
            var room=(await Send(HttpMethod.Post,"admin/rooms",new {number="J01",typeId=type,capacity=2,initialCleaning="LIMPIA",inspectionConfirmed=true})).Body.GetProperty("id").GetGuid();
            using var bitmap=new SKBitmap(4,4);bitmap.Erase(SKColors.Blue);using var image=SKImage.FromBitmap(bitmap);using var png=image.Encode(SKEncodedImageFormat.Png,90);
            using(var form=new MultipartFormDataContent())
            {
                form.Add(new ByteArrayContent(png.ToArray()),"file","synthetic.png");form.Add(new StringContent("1"),"version");
                using var request=new HttpRequestMessage(HttpMethod.Put,$"admin/rooms/{room:D}/photo"){Content=form};request.Headers.Add("X-CSRF-TOKEN",await Token());
                Assert.Equal(HttpStatusCode.OK,(await client.SendAsync(request)).StatusCode);
            }
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Put,$"admin/room-types/{type:D}/base-rate",new {amount="100.00",expectedVersion=0})).Status);
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Put,$"admin/rooms/{room:D}/publication",new {published=true,version=2})).Status);
            var local=TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow,TimeZoneInfo.FindSystemTimeZoneById("America/Lima"));var today=DateOnly.FromDateTime(local.DateTime);var tomorrow=today.AddDays(1);
            var availability=$"public/availability?arrival={today:yyyy-MM-dd}&departure={tomorrow:yyyy-MM-dd}&guests=1";
            Assert.Single((await Get(availability)).GetProperty("items").EnumerateArray());
            var quote=await Get($"operations/quote?roomId={room:D}&arrival={today:yyyy-MM-dd}&departure={tomorrow:yyyy-MM-dd}&guests=1");
            var created=await Send(HttpMethod.Post,"operations/reservations",new {roomId=room,arrival=today,departure=tomorrow,guests=1,quoteToken=quote.GetProperty("quoteToken").GetString(),guestName="Huésped sintético",contact=new {email="visitor@example.test",phone=(string?)null},channel="PRESENCIAL",contactName="Contacto sintético"},true);
            Assert.Equal(HttpStatusCode.Created,created.Status);var reservation=created.Body.GetProperty("id").GetGuid();
            Assert.Equal(HttpStatusCode.Created,(await Send(HttpMethod.Post,$"reservations/{reservation:D}/payments",new {scenario="STANDARD_DEMO"},true)).Status);
            var checkin=await Send(HttpMethod.Post,$"operations/reservations/{reservation:D}/check-in",new {identityVerified=true},true);
            if(TimeOnly.FromDateTime(local.DateTime)<new TimeOnly(14,0))
            {
                Assert.Equal(HttpStatusCode.Conflict,checkin.Status);return;
            }
            Assert.Equal(HttpStatusCode.OK,checkin.Status);
            var checkout=await Send(HttpMethod.Post,$"operations/reservations/{reservation:D}/check-out",new {},true);Assert.Equal(HttpStatusCode.OK,checkout.Status);
            var task=checkout.Body.GetProperty("cleaningTaskId").GetGuid();
            var worker=await Send(HttpMethod.Post,"admin/users",new {name="Limpieza sintética",email="cleaner@example.test",password,role="HOUSEKEEPING"});Assert.Equal(HttpStatusCode.Created,worker.Status);
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Put,$"operations/cleaning-tasks/{task:D}/assignee",new {assigneeId=worker.Body.GetProperty("id").GetGuid(),version=1})).Status);
            var future=today.AddDays(3);var futureEnd=future.AddDays(1);
            var futureQuote=await Get($"operations/quote?roomId={room:D}&arrival={future:yyyy-MM-dd}&departure={futureEnd:yyyy-MM-dd}&guests=1");
            var futureCreated=await Send(HttpMethod.Post,"operations/reservations",new {roomId=room,arrival=future,departure=futureEnd,guests=1,quoteToken=futureQuote.GetProperty("quoteToken").GetString(),guestName="Huésped sintético",contact=new {email="future@example.test",phone=(string?)null},channel="PRESENCIAL",contactName="Contacto sintético"},true);
            Assert.Equal(HttpStatusCode.Created,futureCreated.Status);var futureReservation=futureCreated.Body.GetProperty("id").GetGuid();
            Assert.Equal(HttpStatusCode.Created,(await Send(HttpMethod.Post,$"reservations/{futureReservation:D}/payments",new {scenario="STANDARD_DEMO"},true)).Status);
            Assert.Equal(HttpStatusCode.NoContent,(await Send(HttpMethod.Post,"auth/logout",new {})).Status);
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Post,"auth/login",new {email="cleaner@example.test",password})).Status);
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Post,$"housekeeping/tasks/{task:D}/start",new {},true)).Status);
            Assert.Equal(HttpStatusCode.NotFound,(await Send(HttpMethod.Post,$"operations/rooms/{room:D}/incidents",new {taskId=Guid.NewGuid(),severity="NORMAL",description="Incidencia sintética"},true)).Status);
            var critical=await Send(HttpMethod.Post,$"operations/rooms/{room:D}/incidents",new {taskId=task,severity="CRITICA",description="Incidencia sintética"},true);
            Assert.Equal(HttpStatusCode.Created,critical.Status);var incident=critical.Body.GetProperty("id").GetGuid();
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM rooms.incident_reservation_impacts WHERE incident_id='{incident:D}' AND reservation_id='{futureReservation:D}'"));
            Assert.Equal("CONFIRMADA",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{futureReservation:D}'"));
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM rooms.outbox_events WHERE resource_id='{incident:D}' AND type='CriticalIncidentOpened' AND cardinality(recipient_ids)>0"));
            Assert.Equal(HttpStatusCode.Forbidden,(await Send(HttpMethod.Post,$"admin/incidents/{incident:D}/resolve",new {verified=true,reason="Inspección"},true)).Status);
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Post,$"housekeeping/tasks/{task:D}/complete",new {},true)).Status);
            Assert.Equal(HttpStatusCode.NoContent,(await Send(HttpMethod.Post,"auth/logout",new {})).Status);
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Post,"auth/login",new {email="admin@example.test",password})).Status);
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM rooms.operational_blocks WHERE room_id='{room:D}' AND kind='CRITICO' AND closed_at IS NULL"));
            var currentRoom=(await Get("admin/rooms")).GetProperty("items").EnumerateArray().Single(x=>x.GetProperty("id").GetGuid()==room);
            var publication=await Send(HttpMethod.Put,$"admin/rooms/{room:D}/publication",new {published=true,version=currentRoom.GetProperty("version").GetInt64()});
            Assert.Equal(HttpStatusCode.OK,publication.Status);Assert.Equal("FUERA_DE_SERVICIO",publication.Body.GetProperty("operability").GetString());
            Assert.Empty((await Get(availability)).GetProperty("items").EnumerateArray());
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Post,$"admin/incidents/{incident:D}/resolve",new {verified=true,reason="Inspección sintética"},true)).Status);
            Assert.Single((await Get(availability)).GetProperty("items").EnumerateArray());
            var blocked=await Send(HttpMethod.Post,$"admin/rooms/{room:D}/maintenance",new {startDate=today,endDate=tomorrow,reason="Trabajo sintético"},true);
            Assert.Equal(HttpStatusCode.Created,blocked.Status);Assert.Empty((await Get(availability)).GetProperty("items").EnumerateArray());
            var block=blocked.Body.GetProperty("id").GetGuid();Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Post,$"admin/maintenance/{block:D}/close",new {verified=true,reason="Inspección sintética"},true)).Status);
            Assert.Single((await Get(availability)).GetProperty("items").EnumerateArray());
            Assert.Equal("LIMPIA",await Scalar($"SELECT cleaning FROM rooms.rooms WHERE id='{room:D}'"));
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM rooms.cleaning_tasks WHERE id='{task:D}' AND status='COMPLETADA'"));
        }
        finally {Stop(host);try{dir.Delete(true);}catch(IOException){}catch(UnauthorizedAccessException){}}
    }
}
