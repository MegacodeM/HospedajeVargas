using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Hv.Billing.Infrastructure;
using Hv.Rooms.Infrastructure;
using Hv.Website.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Npgsql;
using SkiaSharp;
using Testcontainers.PostgreSql;
using Xunit;
namespace Hv.IntegrationTests;
public sealed partial class HttpsCsrfTests
{
    [Fact] public async Task RoomCatalog_migrates_and_publishes_real_shared_media()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await using var sql=new NpgsqlConnection(db);await sql.OpenAsync();
        async Task<object?> Scalar(string s){await using var cmd=new NpgsqlCommand(s,sql);return await cmd.ExecuteScalarAsync();}
        await Scalar("CREATE DATABASE hv_catalog_fresh");
        await IdentityMigrationTests.MigrateWithHostAsync(new NpgsqlConnectionStringBuilder(db){Database="hv_catalog_fresh"}.ConnectionString);
        await MigrateT05Async(db);
        var oldMigration=new MigrationBuilder("Npgsql.EntityFrameworkCore.PostgreSQL");
        typeof(RoomInventory).GetMethod("Up",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.Invoke(new RoomInventory(),[oldMigration]);
        foreach(var operation in oldMigration.Operations.Cast<SqlOperation>()) await Scalar(operation.Sql);
        await Scalar("CREATE TABLE rooms.__inventory_migrations(\"MigrationId\" varchar(150) PRIMARY KEY,\"ProductVersion\" varchar(32) NOT NULL); INSERT INTO rooms.__inventory_migrations VALUES ('202612110001_RoomInventory','10.0.16')");
        await using (var pricing=new PricingDb(new DbContextOptionsBuilder<PricingDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__pricing_migrations","billing")).Options)) await pricing.Database.MigrateAsync();
        await using (var website=new ContentDb(new DbContextOptionsBuilder<ContentDb>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__content_migrations","website")).Options)) await website.Database.MigrateAsync();
        await Scalar("UPDATE rooms.projection_versions SET version=17 WHERE name='catalog'");
        var previous=await Scalar("SELECT 'rooms.outbox_events'::regclass::oid");
        await IdentityMigrationTests.MigrateWithHostAsync(db);
        Assert.Equal(previous,await Scalar("SELECT 'rooms.outbox_events'::regclass::oid"));
        Assert.Equal(17L,await Scalar("SELECT version FROM rooms.projection_versions WHERE name='catalog'"));
        var password=Guid.NewGuid().ToString("N");await InitialAdministratorTests.RunBootstrap(db,password);
        using var rsa=RSA.Create(2048);var csr=new CertificateRequest("CN=localhost",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        using var cert=csr.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2),DateTimeOffset.UtcNow.AddHours(1));
        var dir=Directory.CreateTempSubdirectory("hv-room-catalog-");var ring=Directory.CreateDirectory(Path.Combine(dir.FullName,"ring")).FullName;
        var media=Directory.CreateDirectory(Path.Combine(dir.FullName,"media")).FullName;var pfx=Path.Combine(dir.FullName,"temporary.pfx");
        System.Diagnostics.Process? host=null, replica=null;
        try
        {
            await File.WriteAllBytesAsync(pfx,cert.Export(X509ContentType.Pfx,password));var port=FreePort();host=StartHost(port,pfx,password,ring,db,media);
            using var handler=new HttpClientHandler{ServerCertificateCustomValidationCallback=(_,c,_,_)=>c?.GetCertHashString()==cert.GetCertHashString()};
            using var client=new HttpClient(handler){BaseAddress=new Uri($"https://127.0.0.1:{port}/api/v1/")};await WaitReady(client,port,host);
            async Task<JsonElement> Get(string path)=>await client.GetFromJsonAsync<JsonElement>(path);
            async Task<string> Token()=>(await Get("auth/csrf")).GetProperty("requestToken").GetString()!;
            async Task<JsonElement> Send(HttpMethod method,string path,object body,string? token,int expected)
            {
                using var request=new HttpRequestMessage(method,path){Content=JsonContent.Create(body)};if(token!=null)request.Headers.Add("X-CSRF-TOKEN",token);
                using var response=await client.SendAsync(request);Assert.True((int)response.StatusCode==expected,$"{method} {path}: expected {expected}, got {(int)response.StatusCode}");
                return expected is 200 or 201?await response.Content.ReadFromJsonAsync<JsonElement>():default;
            }
            Assert.Empty((await Get("public/rooms")).GetProperty("items").EnumerateArray());
            var missing=Guid.NewGuid();await Send(HttpMethod.Put,$"admin/rooms/{missing:D}/publication",new {published=true,version=1},await Token(),401);
            await Send(HttpMethod.Post,"auth/register",new {name="Cliente de prueba",email="demo@example.test",password},await Token(),201);
            await Send(HttpMethod.Post,"auth/login",new {email="demo@example.test",password},await Token(),200);
            await Send(HttpMethod.Put,$"admin/rooms/{missing:D}/publication",new {published=true,version=1},await Token(),403);
            await Send(HttpMethod.Post,"auth/logout",new {},await Token(),204);
            await Send(HttpMethod.Post,"auth/login",new {email="admin@example.test",password},await Token(),200);var csrf=await Token();
            var type=(await Send(HttpMethod.Post,"admin/room-types",new {name="Doble",description="Habitación sintética",capacity=2},csrf,201)).GetProperty("id").GetGuid();
            var room=(await Send(HttpMethod.Post,"admin/rooms",new {number="A01",typeId=type,capacity=2,initialCleaning="LIMPIA",inspectionConfirmed=true},csrf,201)).GetProperty("id").GetGuid();
            var unpublished=(await Send(HttpMethod.Post,"admin/rooms",new {number="A02",typeId=type,capacity=2,initialCleaning="LIMPIA",inspectionConfirmed=true},csrf,201)).GetProperty("id").GetGuid();
            var path=$"admin/rooms/{room:D}";
            await Send(HttpMethod.Put,path+"/publication",new {published=true,version=1},null,400);
            await Send(HttpMethod.Put,path+"/publication",new {published=true,version=1},csrf,409);
            async Task<JsonElement> Photo(byte[] bytes,long version,int expected)
            {
                using var form=new MultipartFormDataContent();form.Add(new ByteArrayContent(bytes),"file","../../bad.jpg");form.Add(new StringContent(version.ToString()),"version");
                using var request=new HttpRequestMessage(HttpMethod.Put,path+"/photo"){Content=form};request.Headers.Add("X-CSRF-TOKEN",csrf);
                using var response=await client.SendAsync(request);Assert.True((int)response.StatusCode==expected,$"photo expected {expected}, got {(int)response.StatusCode}");
                return expected==200?await response.Content.ReadFromJsonAsync<JsonElement>():default;
            }
            await Photo("invalid"u8.ToArray(),1,415);await Photo(new byte[5*1024*1024+1],1,413);
            using var bitmap=new SKBitmap(4,4);bitmap.Erase(SKColors.Blue);using var image=SKImage.FromBitmap(bitmap);using var png=image.Encode(SKEncodedImageFormat.Png,90);
            using(var noToken=new MultipartFormDataContent())
            {
                noToken.Add(new ByteArrayContent(png.ToArray()),"file","demo.png");noToken.Add(new StringContent("1"),"version");
                Assert.Equal(HttpStatusCode.BadRequest,(await client.PutAsync(path+"/photo",noToken)).StatusCode);
            }
            var first=await Photo(png.ToArray(),1,200);var firstUrl=first.GetProperty("photo").GetProperty("url").GetString()!;
            Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync(firstUrl)).StatusCode);
            await Send(HttpMethod.Put,path+"/publication",new {published=true,version=2},csrf,409);
            await Send(HttpMethod.Put,$"admin/room-types/{type:D}/base-rate",new {amount="100.00",expectedVersion=0},csrf,200);
            await Send(HttpMethod.Put,path+"/publication",new {published=true,version=2},csrf,200);
            await Send(HttpMethod.Put,path+"/publication",new {published=false,version=2},csrf,409);
            var catalog=await Get("public/rooms?guests=2");Assert.Single(catalog.GetProperty("items").EnumerateArray());
            using(var anonymousHandler=new HttpClientHandler{ServerCertificateCustomValidationCallback=(_,c,_,_)=>c?.GetCertHashString()==cert.GetCertHashString()})
            using(var anonymous=new HttpClient(anonymousHandler){BaseAddress=client.BaseAddress})
            {
                var publicCatalog=await anonymous.GetFromJsonAsync<JsonElement>("public/rooms");Assert.Single(publicCatalog.GetProperty("items").EnumerateArray());
                Assert.Equal(HttpStatusCode.OK,(await anonymous.GetAsync($"public/rooms/{room:D}")).StatusCode);
            }
            var item=catalog.GetProperty("items")[0];Assert.Equal("100.00",item.GetProperty("indicativeNightPrice").GetString());
            Assert.False(item.TryGetProperty("number",out _));Assert.Equal(room,item.GetProperty("id").GetGuid());
            Assert.Equal(room,(await Get($"public/rooms/{room:D}")).GetProperty("id").GetGuid());
            Assert.Single((await Get($"public/rooms?typeId={type:D}")).GetProperty("items").EnumerateArray());
            Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync($"public/rooms/{unpublished:D}")).StatusCode);
            Assert.Empty((await Get("public/rooms?guests=3")).GetProperty("items").EnumerateArray());
            var second=FreePort();replica=StartHost(second,pfx,password,ring,db,media);await WaitReady(client,second,replica);
            Assert.Equal(await client.GetByteArrayAsync(firstUrl),await client.GetByteArrayAsync($"https://127.0.0.1:{second}{firstUrl}"));
            var count=await Scalar("SELECT count(*) FROM rooms.outbox_events");var projection=await Scalar("SELECT version FROM rooms.projection_versions WHERE name='catalog'");
            var photoCount=await Scalar("SELECT count(*) FROM rooms.photos");
            await Scalar("CREATE FUNCTION reporting.test_catalog_failure() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'synthetic'; END $$; CREATE TRIGGER test_catalog_failure BEFORE INSERT ON reporting.audit_entries FOR EACH ROW EXECUTE FUNCTION reporting.test_catalog_failure()");
            await Send(HttpMethod.Put,path+"/publication",new {published=false,version=3},csrf,503);
            Assert.Equal(room,(await Get($"public/rooms/{room:D}")).GetProperty("id").GetGuid());
            await Photo(png.ToArray(),3,503);
            Assert.Equal(count,await Scalar("SELECT count(*) FROM rooms.outbox_events"));Assert.Equal(projection,await Scalar("SELECT version FROM rooms.projection_versions WHERE name='catalog'"));
            Assert.Equal(photoCount,await Scalar("SELECT count(*) FROM rooms.photos"));
            Assert.Equal(firstUrl,(await Get($"public/rooms/{room:D}")).GetProperty("photo").GetProperty("url").GetString());
            await Scalar("DROP TRIGGER test_catalog_failure ON reporting.audit_entries");
            using var jpg=image.Encode(SKEncodedImageFormat.Jpeg,90);var updated=await Photo(jpg.ToArray(),3,200);var updatedUrl=updated.GetProperty("photo").GetProperty("url").GetString()!;
            Assert.NotEqual(firstUrl,updatedUrl);Assert.Equal(await client.GetByteArrayAsync(updatedUrl),await client.GetByteArrayAsync($"https://127.0.0.1:{second}{updatedUrl}"));
            await Photo("not raster"u8.ToArray(),4,415);await Photo(new byte[5*1024*1024+1],4,413);
            Assert.Equal(updatedUrl,(await Get($"public/rooms/{room:D}")).GetProperty("photo").GetProperty("url").GetString());
            using var webp=image.Encode(SKEncodedImageFormat.Webp,90);var final=await Photo(webp.ToArray(),4,200);var finalUrl=final.GetProperty("photo").GetProperty("url").GetString()!;
            Assert.NotEqual(updatedUrl,finalUrl);Assert.Equal(await client.GetByteArrayAsync(finalUrl),await client.GetByteArrayAsync($"https://127.0.0.1:{second}{finalUrl}"));
            await Send(HttpMethod.Put,path+"/publication",new {published=false,version=5},csrf,200);
            Assert.Empty((await Get("public/rooms")).GetProperty("items").EnumerateArray());
            Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync($"public/rooms/{room:D}")).StatusCode);
        }
        finally{Stop(replica);Stop(host);dir.Delete(true);}
    }
}
