using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Npgsql;
using Microsoft.EntityFrameworkCore;
using Hv.Rooms.Infrastructure;
using Hv.Website.Infrastructure;
using Hv.Website.Application;
using Hv.Rooms.Application;
using Hv.Billing.Application;
using Hv.Billing.Contracts;
using Hv.Billing.Infrastructure;
using Hv.BuildingBlocks.Time;
using Hv.BuildingBlocks.Transactions;
using HospedajeVargas.Api.Orchestration;
using Microsoft.AspNetCore.DataProtection;
using Testcontainers.PostgreSql;
using Xunit;
namespace Hv.IntegrationTests;
public sealed partial class HttpsCsrfTests
{
    [Fact]
    public async Task Pricing_migrations_versions_overlaps_and_rollback()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync(); var db=pg.GetConnectionString();
        await MigrateT05Async(db);
        await using var sql=new NpgsqlConnection(db); await sql.OpenAsync();
        async Task<object?> Scalar(string query){await using var cmd=new NpgsqlCommand(query,sql);return await cmd.ExecuteScalarAsync();}
        await using (var rooms=new InventoryDb(new DbContextOptionsBuilder<InventoryDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__inventory_migrations","rooms")).Options)) await rooms.Database.MigrateAsync();
        await using (var website=new ContentDb(new DbContextOptionsBuilder<ContentDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__content_migrations","website")).Options)) await website.Database.MigrateAsync();
        var prior=await Scalar("SELECT 'billing.outbox_events'::regclass::oid");
        await IdentityMigrationTests.MigrateWithHostAsync(db);
        Assert.Equal(prior,await Scalar("SELECT 'billing.outbox_events'::regclass::oid"));
        await Scalar("CREATE DATABASE hv_academic_local");
        var fresh=new NpgsqlConnectionStringBuilder(db){Database="hv_academic_local"}.ConnectionString;
        await IdentityMigrationTests.MigrateWithHostAsync(fresh);
        var root=new DirectoryInfo(AppContext.BaseDirectory);
        while(root is not null && !File.Exists(Path.Combine(root.FullName,"HospedajeVargas.sln"))) root=root.Parent;
        Assert.NotNull(root);
        var fixturePath=Path.Combine(root!.FullName,"src","HospedajeVargas.Api","Orchestration","AcademicPolicyFixture.sql");
        await using (var wrong=new NpgsqlConnection(db))
        {
            await wrong.OpenAsync();
            await using var fixture=new NpgsqlCommand(await File.ReadAllTextAsync(fixturePath),wrong);
            await Assert.ThrowsAsync<PostgresException>(()=>fixture.ExecuteNonQueryAsync());
        }
        await using (var academic=new NpgsqlConnection(fresh))
        {
            await academic.OpenAsync();
            await using(var fixture=new NpgsqlCommand(await File.ReadAllTextAsync(fixturePath),academic)) await fixture.ExecuteNonQueryAsync();
            await using(var check=new NpgsqlCommand("SELECT count(*) FROM website.policies WHERE version='academic-dp02-06-v1' AND active",academic)) Assert.Equal(1L,await check.ExecuteScalarAsync());
        }
        var password=Guid.NewGuid().ToString("N"); await InitialAdministratorTests.RunBootstrap(db,password);
        using var rsa=RSA.Create(2048); var csr=new CertificateRequest("CN=localhost",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        using var cert=csr.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2),DateTimeOffset.UtcNow.AddHours(1));
        var dir=Directory.CreateTempSubdirectory("hv-pricing-"); var ring=Directory.CreateDirectory(Path.Combine(dir.FullName,"ring")).FullName; var pfx=Path.Combine(dir.FullName,"ephemeral.pfx");
        System.Diagnostics.Process? host=null;
        try
        {
            await File.WriteAllBytesAsync(pfx,cert.Export(X509ContentType.Pfx,password)); var port=FreePort(); host=StartHost(port,pfx,password,ring,db);
            using var handler=new HttpClientHandler {ServerCertificateCustomValidationCallback=(_,c,_,_)=>c?.GetCertHashString()==cert.GetCertHashString()};
            using var client=new HttpClient(handler){BaseAddress=new Uri($"https://127.0.0.1:{port}/api/v1/")}; await WaitReady(client,port,host);
            async Task<JsonElement> Get(string path)=>await client.GetFromJsonAsync<JsonElement>(path);
            async Task<string> Token()=>(await Get("auth/csrf")).GetProperty("requestToken").GetString()!;
            async Task<JsonElement> Send(HttpMethod method,string path,object body,string? token,int expected)
            {
                using var req=new HttpRequestMessage(method,path){Content=JsonContent.Create(body)};if(token!=null) req.Headers.Add("X-CSRF-TOKEN",token);
                using var res=await client.SendAsync(req); Assert.True((int)res.StatusCode==expected,$"{method} {path}: expected {expected}, got {(int)res.StatusCode}");
                return expected is 200 or 201 ? await res.Content.ReadFromJsonAsync<JsonElement>() : default;
            }
            Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync("admin/rates/base")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync("operations/quote")).StatusCode);
            await Send(HttpMethod.Post,"auth/register",new {name="Cliente sintético",email="cliente@example.test",password},await Token(),201);
            await Send(HttpMethod.Post,"auth/login",new {email="cliente@example.test",password},await Token(),200);
            Assert.Equal(HttpStatusCode.Forbidden,(await client.GetAsync("admin/rates/base")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden,(await client.GetAsync("operations/quote")).StatusCode);
            await Send(HttpMethod.Post,"auth/logout",new {},await Token(),204);
            await Send(HttpMethod.Post,"auth/login",new {email="admin@example.test",password},await Token(),200); var csrf=await Token();
            var type=await Send(HttpMethod.Post,"admin/room-types",new {name="Tipo sintético",description="Prueba",capacity=2},csrf,201);
            var typeId=type.GetProperty("id").GetGuid(); var basePath=$"admin/room-types/{typeId}/base-rate";
            await Send(HttpMethod.Put,basePath,new {amount="100.00",expectedVersion=0},null,400);
            await Send(HttpMethod.Put,basePath,new {amount="100.001",expectedVersion=0},csrf,400);
            var baseRate=await Send(HttpMethod.Put,basePath,new {amount="100.00",expectedVersion=0},csrf,200);
            Assert.Equal("100.00",baseRate.GetProperty("amount").GetString());
            await Send(HttpMethod.Put,basePath,new {amount="120.00",expectedVersion=1},csrf,200);
            await Send(HttpMethod.Put,basePath,new {amount="120.00",expectedVersion=1},csrf,409);
            Assert.Equal(2L,await Scalar("SELECT count(*) FROM billing.base_rates"));
            var arrival=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow,TimeZoneInfo.FindSystemTimeZoneById("America/Lima")).DateTime).AddDays(30);
            var departure=arrival.AddDays(3);
            var first=await Send(HttpMethod.Post,"admin/rates/festive",new {typeId,startDate=arrival.AddDays(1),endDate=arrival.AddDays(2),amount="150.00"},csrf,201);
            await Send(HttpMethod.Post,"admin/rates/festive",new {typeId,startDate=arrival.AddDays(1),endDate=arrival.AddDays(3),amount="150.00"},csrf,409);
            var adjacent=await Send(HttpMethod.Post,"admin/rates/festive",new {typeId,startDate=arrival.AddDays(2),endDate=arrival.AddDays(4),amount="150.00"},csrf,201);
            var id=first.GetProperty("id").GetGuid(); await Send(HttpMethod.Patch,$"admin/rates/festive/{id}",new {amount="160.00",version=1},csrf,200);
            Assert.Equal(3L,await Scalar("SELECT count(*) FROM billing.festive_rates"));
            await Send(HttpMethod.Patch,$"admin/rates/festive/{adjacent.GetProperty("id").GetGuid()}",new {active=false,version=1},csrf,200);
            // AT-RF-026: el segundo intervalo empieza dentro del primero; el tercero es contiguo.
            await Send(HttpMethod.Post,"admin/rates/festive",new {typeId,startDate=arrival.AddDays(10),endDate=arrival.AddDays(12),amount="150.00"},csrf,201);
            await Send(HttpMethod.Post,"admin/rates/festive",new {typeId,startDate=arrival.AddDays(11),endDate=arrival.AddDays(13),amount="150.00"},csrf,409);
            await Send(HttpMethod.Post,"admin/rates/festive",new {typeId,startDate=arrival.AddDays(12),endDate=arrival.AddDays(14),amount="150.00"},csrf,201);
            async Task<int> Compete()
            {
                using var req=new HttpRequestMessage(HttpMethod.Put,basePath){Content=JsonContent.Create(new {amount="100.00",expectedVersion=2})};
                req.Headers.Add("X-CSRF-TOKEN",csrf);using var response=await client.SendAsync(req);return (int)response.StatusCode;
            }
            var competing=await Task.WhenAll(Compete(),Compete()); Assert.Equal(new[]{200,409},competing.Order().ToArray());
            await Send(HttpMethod.Patch,$"admin/rates/festive/{id}",new {amount="150.00",version=2},csrf,200);
            var room=await Send(HttpMethod.Post,"admin/rooms",new {number="101",typeId,capacity=2,initialCleaning="LIMPIA",inspectionConfirmed=true},csrf,201);
            var roomId=room.GetProperty("id").GetGuid();
            // Explicit fixture for T09 publication; no availability assertion is made.
            await Scalar("INSERT INTO website.policies VALUES ('academic-fixture',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp()); INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES ('academic-fixture',1,'Gracias por elegir nuestro hospedaje.','Ingreso desde las 14:00 hasta las 23:59; salida hasta las 12:00; plazo de reserva pendiente: 15 minutos. Cancelación ordinaria antes de la hora de ingreso.')");
            var query=$"?roomId={roomId:D}&arrival={arrival:yyyy-MM-dd}&departure={departure:yyyy-MM-dd}&guests=2";
            Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync("public/quote"+query)).StatusCode);
            Assert.Equal(HttpStatusCode.OK,(await client.GetAsync("operations/quote"+query)).StatusCode);
            await Scalar($"UPDATE rooms.rooms SET published=true WHERE id='{roomId:D}'");
            Assert.Equal(HttpStatusCode.BadRequest,(await client.GetAsync($"public/quote?roomId={roomId:D}&arrival={arrival:yyyy-MM-dd}&departure={departure:yyyy-MM-dd}&guests=3")).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,(await client.GetAsync($"public/quote?roomId={roomId:D}&arrival={departure:yyyy-MM-dd}&departure={arrival:yyyy-MM-dd}&guests=2")).StatusCode);
            var quote=await Get("public/quote"+query);
            Assert.Equal("350.00",quote.GetProperty("total").GetString());
            Assert.Equal(new[]{"100.00","150.00","100.00"},quote.GetProperty("nights").EnumerateArray().Select(x=>x.GetProperty("amount").GetString()));
            Assert.Contains("Gracias por elegir",quote.GetProperty("policyText").GetString());
            Assert.False(string.IsNullOrWhiteSpace(quote.GetProperty("quoteToken").GetString()));
            await using (var validationConnection=new NpgsqlConnection(db))
            await using (var inventory=new InventoryDb(new DbContextOptionsBuilder<InventoryDb>().UseNpgsql(validationConnection).Options))
            await using (var pricing=new PricingDb(new DbContextOptionsBuilder<PricingDb>().UseNpgsql(validationConnection).Options))
            await using (var content=new ContentDb(new DbContextOptionsBuilder<ContentDb>().UseNpgsql(validationConnection).Options))
            {
                var roomsFacade=new RoomsFacade(new InventoryStore(inventory),null!,null!);
                var websiteFacade=new WebsiteFacade(new ContentStore(content),null!,null!);
                var dependencies=new QuoteDependencies(validationConnection,[inventory,pricing,content],roomsFacade,websiteFacade);
                var protection=DataProtectionProvider.Create(new DirectoryInfo(ring),b=>b.SetApplicationName("HospedajeVargas").ProtectKeysWithCertificate(cert));
                var service=new QuoteService(dependencies,new PricingStore(pricing),new QuoteToken(protection),new SystemClock(TimeProvider.System));
                var request=new QuoteRequest(roomId,arrival,departure,2);
                var signed=quote.GetProperty("quoteToken").GetString()!;
                Assert.Equal(350m,(await service.ValidateAsync(signed,request,"PUBLIC",null,default)).Total);
                await SharedUnitOfWork.ExecuteAsync(validationConnection,[inventory,pricing,content],async ct=>
                    Assert.Equal(350m,(await service.ValidateAsync(signed,request,"PUBLIC",null,ct)).Total));
                await Send(HttpMethod.Put,basePath,new {amount="110.00",expectedVersion=3},csrf,200);
                Assert.Equal(409,(await Assert.ThrowsAsync<PricingFault>(()=>service.ValidateAsync(signed,request,"PUBLIC",null,default))).Status);
                var next=await Get("public/quote"+query);
                await Send(HttpMethod.Put,"admin/website/policy-text",new {displayText="Consulte las condiciones antes de reservar.",revision=1},csrf,200);
                Assert.Equal(409,(await Assert.ThrowsAsync<PricingFault>(()=>service.ValidateAsync(next.GetProperty("quoteToken").GetString()!,request,"PUBLIC",null,default))).Status);
            }
            await Scalar("CREATE FUNCTION reporting.test_billing_failure() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'synthetic'; END $$; CREATE TRIGGER test_billing_failure BEFORE INSERT ON reporting.audit_entries FOR EACH ROW EXECUTE FUNCTION reporting.test_billing_failure()");
            var beforeEvents=await Scalar("SELECT count(*) FROM billing.outbox_events");
            var beforeProjection=await Scalar("SELECT version FROM billing.projection_versions WHERE name='catalog'");
            await Send(HttpMethod.Put,basePath,new {amount="130.00",expectedVersion=4},csrf,503);
            Assert.Equal(4L,await Scalar("SELECT count(*) FROM billing.base_rates"));
            Assert.Equal(beforeEvents,await Scalar("SELECT count(*) FROM billing.outbox_events"));
            Assert.Equal(beforeProjection,await Scalar("SELECT version FROM billing.projection_versions WHERE name='catalog'"));
        }
        finally {Stop(host);dir.Delete(true);}
    }
}
