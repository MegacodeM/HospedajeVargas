using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Hv.BuildingBlocks.Events;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Hv.IntegrationTests;

public sealed partial class HttpsCsrfTests
{
    [Fact]
    public async Task Notifications_worker_and_https_inbox_enforce_ownership_and_csrf()
    {
        await using var pg = new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c => { foreach (var ports in c.HostConfig.PortBindings.Values) foreach (var p in ports) p.HostIP = "127.0.0.1"; }).Build();
        await pg.StartAsync(); var db = pg.GetConnectionString(); await IdentityMigrationTests.MigrateWithHostAsync(db);
        var password = Guid.NewGuid().ToString("N"); await InitialAdministratorTests.RunBootstrap(db, password);
        await using var sql = new NpgsqlConnection(db); await sql.OpenAsync();
        var admin = (Guid)(await new NpgsqlCommand("SELECT id FROM identity.users WHERE normalized_email='ADMIN@EXAMPLE.TEST'", sql).ExecuteScalarAsync())!;
        using var rsa = RSA.Create(2048); var csr = new CertificateRequest("CN=localhost", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var cert = csr.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2), DateTimeOffset.UtcNow.AddHours(1));
        var dir = Directory.CreateTempSubdirectory("hv-notifications-"); var ring = Directory.CreateDirectory(Path.Combine(dir.FullName,"keys")).FullName; var pfx = Path.Combine(dir.FullName,"temporary.pfx");
        System.Diagnostics.Process? host = null; System.Diagnostics.Process? replica = null;
        try
        {
            await File.WriteAllBytesAsync(pfx, cert.Export(X509ContentType.Pfx,password));
            var port = FreePort(); var port2 = FreePort(); host = StartHost(port,pfx,password,ring,db); replica = StartHost(port2,pfx,password,ring,db);
            using var handler = new HttpClientHandler { ServerCertificateCustomValidationCallback = (_,c,_,_) => c?.GetCertHashString()==cert.GetCertHashString() };
            using var client = new HttpClient(handler) { BaseAddress = new Uri($"https://127.0.0.1:{port}/api/v1/") };
            await WaitReady(client,port,host); await WaitReady(client,port2,replica);
            Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync("me/notifications")).StatusCode);
            var token = (await client.GetFromJsonAsync<JsonElement>("auth/csrf")).GetProperty("requestToken").GetString()!;
            using (var login = new HttpRequestMessage(HttpMethod.Post,"auth/login") { Content = JsonContent.Create(new { email="admin@example.test",password }) })
            { login.Headers.Add("X-CSRF-TOKEN",token); Assert.Equal(HttpStatusCode.OK,(await client.SendAsync(login)).StatusCode); }
            token = (await client.GetFromJsonAsync<JsonElement>("auth/csrf")).GetProperty("requestToken").GetString()!;
            Guid other;
            using (var create = new HttpRequestMessage(HttpMethod.Post,"admin/users") { Content = JsonContent.Create(new { name="Trabajador sintético",email="other@example.test",password,role="HOUSEKEEPING" }) })
            {
                create.Headers.Add("X-CSRF-TOKEN",token); using var response = await client.SendAsync(create);
                Assert.Equal(HttpStatusCode.Created,response.StatusCode); other = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
            }
            var foreignId = Guid.NewGuid();
            await using (var insert = new NpgsqlCommand("INSERT INTO notifications.notifications(id,event_id,recipient_id,kind,resource_id,message,created_at) VALUES(@id,@event,@recipient,'CLEANING_ASSIGNED',@resource,'Tarea de limpieza asignada',clock_timestamp())",sql))
            { insert.Parameters.AddWithValue("id",foreignId); insert.Parameters.AddWithValue("event",Guid.NewGuid()); insert.Parameters.AddWithValue("recipient",other); insert.Parameters.AddWithValue("resource",Guid.NewGuid()); await insert.ExecuteNonQueryAsync(); }
            var eventId = Guid.NewGuid(); var resourceId = Guid.NewGuid(); var outbox = new OutboxStore();
            await using (var tx = await sql.BeginTransactionAsync())
            { await outbox.AppendAsync(OutboxProducer.Reservations,sql,tx,new(eventId,OutboxEventType.ReservationConfirmed,DateTimeOffset.UtcNow,resourceId,Guid.NewGuid(),new(),[admin])); await tx.CommitAsync(); }
            long count = 0;
            for (var i=0;i<100 && count==0;i++)
            { await Task.Delay(200); await using var check = new NpgsqlCommand("SELECT count(*) FROM notifications.notifications WHERE event_id=@id",sql); check.Parameters.AddWithValue("id",eventId); count = (long)(await check.ExecuteScalarAsync())!; }
            Assert.Equal(1L,count);
            var page = await client.GetFromJsonAsync<JsonElement>("me/notifications?unread=true&page=1&pageSize=20");
            var item = Assert.Single(page.GetProperty("items").EnumerateArray()); Assert.Equal(resourceId,item.GetProperty("resourceId").GetGuid());
            var id = item.GetProperty("id").GetGuid();
            Assert.Equal(HttpStatusCode.BadRequest,(await client.PutAsJsonAsync($"me/notifications/{id}/read",new {})).StatusCode);
            token = (await client.GetFromJsonAsync<JsonElement>("auth/csrf")).GetProperty("requestToken").GetString()!;
            async Task<HttpResponseMessage> Read(Guid notification) { var request = new HttpRequestMessage(HttpMethod.Put,$"me/notifications/{notification}/read") { Content=JsonContent.Create(new {}) }; request.Headers.Add("X-CSRF-TOKEN",token); return await client.SendAsync(request); }
            Assert.Equal(HttpStatusCode.NotFound,(await Read(foreignId)).StatusCode);
            await using (var foreign = new NpgsqlCommand("SELECT read_at FROM notifications.notifications WHERE id=@id",sql))
            { foreign.Parameters.AddWithValue("id",foreignId); Assert.Equal(DBNull.Value,await foreign.ExecuteScalarAsync()); }
            using var first = await Read(id); Assert.Equal(HttpStatusCode.OK,first.StatusCode);
            var readAt = (await first.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("readAt").GetString();
            using var second = await Read(id); Assert.Equal(readAt,(await second.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("readAt").GetString());
            Assert.Equal(HttpStatusCode.BadRequest,(await client.GetAsync("me/notifications?pageSize=51")).StatusCode);
            using var customerHandler = new HttpClientHandler { ServerCertificateCustomValidationCallback = (_,c,_,_) => c?.GetCertHashString()==cert.GetCertHashString() };
            using var customer = new HttpClient(customerHandler) { BaseAddress=client.BaseAddress };
            var customerToken=(await customer.GetFromJsonAsync<JsonElement>("auth/csrf")).GetProperty("requestToken").GetString()!;
            Guid customerId;
            using (var register=new HttpRequestMessage(HttpMethod.Post,"auth/register") { Content=JsonContent.Create(new {name="Cliente sintético",email="customer@example.test",password}) })
            {
                register.Headers.Add("X-CSRF-TOKEN",customerToken); using var response=await customer.SendAsync(register); Assert.Equal(HttpStatusCode.Created,response.StatusCode);
                customerId=(await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
            }
            using (var login=new HttpRequestMessage(HttpMethod.Post,"auth/login") { Content=JsonContent.Create(new {email="customer@example.test",password}) })
            { login.Headers.Add("X-CSRF-TOKEN",customerToken); Assert.Equal(HttpStatusCode.OK,(await customer.SendAsync(login)).StatusCode); }
            var customerEvent=Guid.NewGuid();
            await using (var tx=await sql.BeginTransactionAsync())
            { await outbox.AppendAsync(OutboxProducer.Reservations,sql,tx,new(customerEvent,OutboxEventType.ReservationConfirmed,DateTimeOffset.UtcNow,Guid.NewGuid(),Guid.NewGuid(),new(),[customerId])); await tx.CommitAsync(); }
            long deliveredCustomer=0;
            for(var i=0;i<100 && deliveredCustomer==0;i++)
            { await Task.Delay(200); await using var check=new NpgsqlCommand("SELECT count(*) FROM notifications.notifications WHERE event_id=@event AND recipient_id=@recipient",sql); check.Parameters.AddWithValue("event",customerEvent); check.Parameters.AddWithValue("recipient",customerId); deliveredCustomer=(long)(await check.ExecuteScalarAsync())!; }
            Assert.Equal(1L,deliveredCustomer);
            var customerPage=await customer.GetFromJsonAsync<JsonElement>("me/notifications"); Assert.Single(customerPage.GetProperty("items").EnumerateArray());
            customerToken=(await customer.GetFromJsonAsync<JsonElement>("auth/csrf")).GetProperty("requestToken").GetString()!;
            using (var foreignRequest=new HttpRequestMessage(HttpMethod.Put,$"me/notifications/{id}/read") { Content=JsonContent.Create(new {}) })
            { foreignRequest.Headers.Add("X-CSRF-TOKEN",customerToken); Assert.Equal(HttpStatusCode.NotFound,(await customer.SendAsync(foreignRequest)).StatusCode); }
            var retryEvent = Guid.NewGuid();
            await new NpgsqlCommand("CREATE FUNCTION notifications.fail_relay_test() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'temporary synthetic failure'; END $$; CREATE TRIGGER fail_relay_test AFTER INSERT ON notifications.notifications FOR EACH ROW EXECUTE FUNCTION notifications.fail_relay_test()",sql).ExecuteNonQueryAsync();
            await using (var tx=await sql.BeginTransactionAsync())
            { await outbox.AppendAsync(OutboxProducer.Reservations,sql,tx,new(retryEvent,OutboxEventType.ReservationExpired,DateTimeOffset.UtcNow,Guid.NewGuid(),Guid.NewGuid(),new(),[admin])); await tx.CommitAsync(); }
            async Task<long> Count(string query) { await using var command=new NpgsqlCommand(query,sql); command.Parameters.AddWithValue("id",retryEvent); return (long)(await command.ExecuteScalarAsync())!; }
            for(var i=0;i<100 && await Count("SELECT count(*) FROM reservations.outbox_deliveries WHERE event_id=@id AND attempts>=1 AND state='PENDING'")==0;i++) await Task.Delay(200);
            Assert.Equal(1L,await Count("SELECT count(*) FROM reservations.outbox_deliveries WHERE event_id=@id AND attempts>=1 AND state='PENDING'"));
            Assert.Equal(0L,await Count("SELECT count(*) FROM notifications.consumed_events WHERE event_id=@id"));
            await new NpgsqlCommand("DROP TRIGGER fail_relay_test ON notifications.notifications; DROP FUNCTION notifications.fail_relay_test()",sql).ExecuteNonQueryAsync();
            for(var i=0;i<100 && await Count("SELECT count(*) FROM reservations.outbox_deliveries WHERE event_id=@id AND state='DELIVERED'")==0;i++) await Task.Delay(200);
            Assert.Equal(1L,await Count("SELECT count(*) FROM reservations.outbox_deliveries WHERE event_id=@id AND attempts>=2 AND state='DELIVERED'"));
            Assert.Equal(1L,await Count("SELECT count(*) FROM notifications.notifications WHERE event_id=@id"));
            Stop(host); host=null; Stop(replica); replica=null;
            var restartEvent=Guid.NewGuid();
            await using (var tx=await sql.BeginTransactionAsync())
            { await outbox.AppendAsync(OutboxProducer.Reservations,sql,tx,new(restartEvent,OutboxEventType.ReservationCancelled,DateTimeOffset.UtcNow,Guid.NewGuid(),Guid.NewGuid(),new(),[admin])); await tx.CommitAsync(); }
            host=StartHost(port,pfx,password,ring,db); await WaitReady(client,port,host);
            long restarted=0;
            for(var i=0;i<100 && restarted==0;i++)
            { await Task.Delay(200); await using var check=new NpgsqlCommand("SELECT count(*) FROM notifications.notifications WHERE event_id=@id",sql); check.Parameters.AddWithValue("id",restartEvent); restarted=(long)(await check.ExecuteScalarAsync())!; }
            Assert.Equal(1L,restarted);
        }
        finally { Stop(host); Stop(replica); try { dir.Delete(true); } catch(IOException) {} catch(UnauthorizedAccessException) {} }
    }
}
