using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Hv.Rooms.Contracts;
using Hv.Rooms.Application;
using Hv.Rooms.Infrastructure;
using Hv.Rooms.Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Hv.IntegrationTests;

public sealed partial class HttpsCsrfTests
{
    [Fact]
    public async Task RoomInventory_migrates_preserves_outbox_and_serves_versioned_admin_endpoints()
    {
        await using var pg = new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c => { foreach(var ports in c.HostConfig.PortBindings.Values) foreach(var p in ports) p.HostIP="127.0.0.1"; }).Build();
        await pg.StartAsync();
        var db = pg.GetConnectionString();
        await using var sql = new NpgsqlConnection(db);
        await sql.OpenAsync();
        async Task<object?> Scalar(string query) { await using var cmd = new NpgsqlCommand(query,sql); return await cmd.ExecuteScalarAsync(); }
        await Scalar("CREATE DATABASE hv_inventory_empty");
        var emptyDb = new NpgsqlConnectionStringBuilder(db) { Database = "hv_inventory_empty" }.ConnectionString;
        await IdentityMigrationTests.MigrateWithHostAsync(emptyDb);
        await using (var fresh = new NpgsqlConnection(emptyDb))
        {
            await fresh.OpenAsync();
            await using var tables = new NpgsqlCommand("SELECT count(*) FROM pg_tables WHERE schemaname='rooms' AND tablename IN ('room_types','rooms','inventory_history','outbox_events','outbox_deliveries','projection_versions')",fresh);
            Assert.Equal(6L,await tables.ExecuteScalarAsync());
        }
        await MigrateT05Async(db);
        await Scalar("UPDATE rooms.projection_versions SET version=17 WHERE name='catalog'");
        var outboxOid = await Scalar("SELECT 'rooms.outbox_events'::regclass::oid");
        await IdentityMigrationTests.MigrateWithHostAsync(db);
        Assert.Equal(outboxOid,await Scalar("SELECT 'rooms.outbox_events'::regclass::oid"));
        Assert.Equal(17L,await Scalar("SELECT version FROM rooms.projection_versions WHERE name='catalog'"));
        var password = Guid.NewGuid().ToString("N");
        await InitialAdministratorTests.RunBootstrap(db,password);
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        using var cert = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2),DateTimeOffset.UtcNow.AddHours(1));
        var directory = Directory.CreateTempSubdirectory("hv-inventory-");
        var pfx = Path.Combine(directory.FullName,"temporary.pfx");
        System.Diagnostics.Process? host = null;
        try
        {
            await File.WriteAllBytesAsync(pfx,cert.Export(X509ContentType.Pfx,password));
            var port = FreePort();
            host = StartHost(port,pfx,password,directory.FullName,db);
            using var handler = new HttpClientHandler { ServerCertificateCustomValidationCallback = (_,c,_,_)=>c?.GetCertHashString()==cert.GetCertHashString() };
            using var client = new HttpClient(handler) { BaseAddress = new Uri($"https://127.0.0.1:{port}/api/v1/") };
            await WaitReady(client,port,host);
            async Task<string> Token() => (await client.GetFromJsonAsync<JsonElement>("auth/csrf")).GetProperty("requestToken").GetString()!;
            async Task<JsonElement> Send(HttpMethod method,string path,object body,string? token,int expected)
            {
                using var msg = new HttpRequestMessage(method,path) { Content=JsonContent.Create(body) };
                if (token != null) msg.Headers.Add("X-CSRF-TOKEN",token);
                using var res = await client.SendAsync(msg);
                Assert.True((int)res.StatusCode==expected,$"{method} {path}: expected {expected}, got {(int)res.StatusCode}");
                return expected is 200 or 201 ? await res.Content.ReadFromJsonAsync<JsonElement>() : default;
            }
            const string types="admin/room-types", rooms="admin/rooms";
            Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync(rooms)).StatusCode);
            var post=HttpMethod.Post; var patch=HttpMethod.Patch; var csrf=await Token();
            var user = new { name="Cliente de prueba", email="cliente@example.test",password };
            await Send(post,"auth/register",user,csrf,201);
            await Send(post,"auth/login",new {user.email,password},csrf,200);
            csrf=await Token();
            Assert.Equal(HttpStatusCode.Forbidden,(await client.GetAsync(types)).StatusCode);
            var createType=new {name="Doble",description="Sintético",capacity=3};
            await Send(post,types,createType,csrf,403);
            await Send(post,"auth/logout",new {},csrf,204);
            await Send(post,"auth/login",new {email="admin@example.test",password},await Token(),200);
            csrf=await Token();
            await Send(post,types,createType,null,400);
            await Send(post,types,new {name="Doble",description="",capacity=101},csrf,400);
            var typeId=(await Send(post,types,createType,csrf,201)).GetProperty("id").GetGuid();
            await Send(post,types,new {name=" doble ",description="",capacity=2},csrf,409);
            await Send(patch,$"{types}/{typeId}",new {description="Cambio",active=false,version=1},csrf,200);
            object Create(Guid type,bool inspected=true,int capacity=2,string number="A01") => new {number,typeId=type,capacity,initialCleaning="LIMPIA",inspectionConfirmed=inspected};
            await Send(post,rooms,Create(typeId),csrf,409);
            await Send(patch,$"{types}/{typeId}",new {active=true,version=1},csrf,409);
            await Send(patch,$"{types}/{typeId}",new {active=true,version=2},csrf,200);
            await Send(post,rooms,Create(Guid.NewGuid()),csrf,409);
            await Send(post,rooms,Create(typeId,false),csrf,400);
            await Send(post,rooms,Create(typeId,true,4),csrf,409);
            var room=await Send(post,rooms,Create(typeId),csrf,201);
            var roomId=room.GetProperty("id").GetGuid();
            Assert.False(room.GetProperty("published").GetBoolean());
            Assert.Equal("LIBRE",room.GetProperty("occupancy").GetString());
            Assert.Equal("LIMPIA",room.GetProperty("cleaning").GetString());
            Assert.Equal("OPERATIVA",room.GetProperty("operability").GetString());
            await Send(post,rooms,Create(typeId,true,2," a01 "),csrf,409);
            var path=$"{rooms}/{roomId}";
            await Send(patch,path,new {occupancy="OCUPADA",version=1},csrf,400);
            async Task<HttpStatusCode> Rename()
            {
                using var msg = new HttpRequestMessage(patch,path) { Content = JsonContent.Create(new {number="A02",version=1}) };
                msg.Headers.Add("X-CSRF-TOKEN",csrf);
                using var response = await client.SendAsync(msg);
                return response.StatusCode;
            }
            var concurrentEdits = await Task.WhenAll(Rename(),Rename());
            Assert.Contains(HttpStatusCode.OK,concurrentEdits);
            Assert.Contains(HttpStatusCode.Conflict,concurrentEdits);
            await Send(patch,path,new {number="A03",version=1},csrf,409);
            await Send(patch,path,new {active=false,version=2},csrf,503);
            await Send(patch,$"{types}/{typeId}",new {capacity=1,version=3},csrf,409);
            await Send(patch,$"{types}/{typeId}",new {active=false,version=3},csrf,409);
            Assert.Equal(1,(await client.GetFromJsonAsync<JsonElement>($"{rooms}?active=true&typeId={typeId}")).GetProperty("total").GetInt32());
            Assert.Equal("Doble",(await client.GetFromJsonAsync<JsonElement>(types)).GetProperty("items")[0].GetProperty("name").GetString());
            Assert.Equal(2L,await Scalar($"SELECT count(*) FROM reporting.audit_entries WHERE resource_id='{roomId}' AND outcome='SUCCESS'"));
            await Scalar("CREATE FUNCTION reporting.test_inventory_failure() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'synthetic failure'; END $$; CREATE TRIGGER test_inventory_failure BEFORE INSERT ON reporting.audit_entries FOR EACH ROW EXECUTE FUNCTION reporting.test_inventory_failure()");
            await Send(patch,path,new {number="Rollback",version=2},csrf,503);
            Assert.Equal("A02",await Scalar($"SELECT number FROM rooms.rooms WHERE id='{roomId}'"));
            Assert.Equal(2L,await Scalar($"SELECT count(*) FROM rooms.inventory_history WHERE room_id='{roomId}'"));
            await Scalar("DROP TRIGGER test_inventory_failure ON reporting.audit_entries");
            await VerifyCommitmentFixture(db,roomId,typeId);
        }
        finally { Stop(host); directory.Delete(true); }
    }

    private static async Task MigrateT05Async(string db)
    {
        // Apply every migration stream that was present at the T05 checkpoint.
        await using var identityBefore = new Hv.Identity.Infrastructure.IdentityDbContext(
            new DbContextOptionsBuilder<Hv.Identity.Infrastructure.IdentityDbContext>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__identity_migrations","identity")).Options);
        await using var reportingBefore = new Hv.Reporting.Infrastructure.ReportingDbContext(
            new DbContextOptionsBuilder<Hv.Reporting.Infrastructure.ReportingDbContext>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__reporting_migrations","reporting")).Options);
        await using var roomsBefore = new RoomsOutboxDbContext(new DbContextOptionsBuilder<RoomsOutboxDbContext>()
            .UseNpgsql(db,o=>o.MigrationsHistoryTable("__rooms_outbox_migrations","rooms")).Options);
        await using var reservationsBefore = new Hv.Reservations.Infrastructure.Outbox.ReservationsOutboxDbContext(
            new DbContextOptionsBuilder<Hv.Reservations.Infrastructure.Outbox.ReservationsOutboxDbContext>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__reservations_outbox_migrations","reservations")).Options);
        await using var billingBefore = new Hv.Billing.Infrastructure.Outbox.BillingOutboxDbContext(
            new DbContextOptionsBuilder<Hv.Billing.Infrastructure.Outbox.BillingOutboxDbContext>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__billing_outbox_migrations","billing")).Options);
        await using var websiteBefore = new Hv.Website.Infrastructure.Outbox.WebsiteOutboxDbContext(
            new DbContextOptionsBuilder<Hv.Website.Infrastructure.Outbox.WebsiteOutboxDbContext>().UseNpgsql(db,o=>o.MigrationsHistoryTable("__website_outbox_migrations","website")).Options);
        foreach (var previous in new DbContext[] { identityBefore,reportingBefore,roomsBefore,reservationsBefore,billingBefore,websiteBefore })
            await previous.Database.MigrateAsync();
    }

    private sealed class CommitmentsFixture(Guid room, bool reservation, bool stay, bool task) : IInventoryCommitments
    {
        public Task<bool?> AllowsChangeAsync(Guid id,Guid type,int capacity,bool active,CancellationToken ct)
        {
            Assert.Equal(room,id);
            return Task.FromResult<bool?>(!(reservation || stay || task));
        }
    }

    private static async Task VerifyCommitmentFixture(string db,Guid room,Guid type)
    {
        foreach(var dependencies in new[] { (true,false,false),(false,true,false),(false,false,true),(false,false,false) })
        {
            await using var connection=new NpgsqlConnection(db);
            await connection.OpenAsync();
            await using var inventory=new InventoryDb(new DbContextOptionsBuilder<InventoryDb>().UseNpgsql(connection).Options);
            await using var reporting=new Hv.Reporting.Infrastructure.ReportingDbContext(new DbContextOptionsBuilder<Hv.Reporting.Infrastructure.ReportingDbContext>().UseNpgsql(connection).Options);
            await using var identity=new Hv.Identity.Infrastructure.IdentityDbContext(new DbContextOptionsBuilder<Hv.Identity.Infrastructure.IdentityDbContext>().UseNpgsql(connection).Options);
            var identityStore=new Hv.Identity.Infrastructure.AuthenticationStore(identity);
            var accounts=new Hv.Identity.Application.IdentityFacade(identityStore,new Hv.Identity.Application.SessionValidator(identityStore),null!,null!,null!,null!,null!);
            var audit=new Hv.Reporting.Infrastructure.AuditWriter(reporting,new Hv.BuildingBlocks.Time.SystemClock(TimeProvider.System),Microsoft.Extensions.Logging.Abstractions.NullLogger<Hv.Reporting.Infrastructure.AuditWriter>.Instance);
            var tx=new HospedajeVargas.Api.Orchestration.InventoryTransaction(connection,[inventory,identity,reporting],accounts,audit,new Hv.BuildingBlocks.Events.OutboxStore());
            var app=new RoomsFacade(new InventoryStore(inventory),tx,new CommitmentsFixture(room,dependencies.Item1,dependencies.Item2,dependencies.Item3));
            await using var admin=new NpgsqlCommand("SELECT u.id FROM identity.users u WHERE normalized_email='ADMIN@EXAMPLE.TEST'",connection);
            var actor=new InventoryActor((Guid)(await admin.ExecuteScalarAsync())!,Guid.Empty,Guid.NewGuid());
            var cmd=new UpdateRoom(2,null,null,null,false);
            if (dependencies != (false,false,false))
            {
                Assert.Equal(409,(await Assert.ThrowsAsync<InventoryException>(()=>app.UpdateAsync(actor,room,cmd,default))).Status);
                Assert.Equal(409,(await Assert.ThrowsAsync<InventoryException>(()=>app.UpdateAsync(actor,type,new UpdateRoomType(3,null,null,2,null),default))).Status);
            }
            else Assert.False((await app.UpdateAsync(actor,room,cmd,default)).Active);
        }
    }
}
