using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Npgsql;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;
using Xunit;

namespace Hv.IntegrationTests;

public sealed partial class HttpsCsrfTests
{
    private sealed class SecurityActor(HttpClient client, string role) : IDisposable
    {
        public HttpClient Client { get; } = client;
        public string Role { get; } = role;
        public string Token { get; set; } = "";
        public void Dispose() => Client.Dispose();
    }

    [Fact]
    public Task P24C5_Identity_and_inventory_enforce_roles_csrf_and_revocation_with_runtime_role() => RunAuthorizationFixture(null);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public Task P24D1_authorization_and_resource_scope(int variant) => RunAuthorizationFixture(variant);

    private async Task RunAuthorizationFixture(int? variant)
    {
        await using var pg = new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c => { foreach (var bindings in c.HostConfig.PortBindings.Values) foreach (var binding in bindings) binding.HostIP = "127.0.0.1"; }).Build();
        await pg.StartAsync();
        await using var redis = variant.HasValue ? new RedisBuilder().WithImage("redis:8.2.3")
            .WithCreateParameterModifier(c => { foreach (var bindings in c.HostConfig.PortBindings.Values) foreach (var binding in bindings) binding.HostIP = "127.0.0.1"; }).Build() : null;
        if (redis is not null) await redis.StartAsync();
        var rootDb = pg.GetConnectionString();
        var migratorPassword = Guid.NewGuid().ToString("N");
        var runtimePassword = Guid.NewGuid().ToString("N");
        await using var sql = new NpgsqlConnection(rootDb);
        await sql.OpenAsync();
        await using (var provision = new NpgsqlCommand($"""
            CREATE ROLE hv_migrator LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE PASSWORD '{migratorPassword}';
            CREATE ROLE hv_runtime LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE PASSWORD '{runtimePassword}';
            GRANT CREATE ON DATABASE postgres TO hv_migrator;
            CREATE EXTENSION IF NOT EXISTS btree_gist;
            CREATE SCHEMA identity AUTHORIZATION hv_migrator; CREATE SCHEMA rooms AUTHORIZATION hv_migrator;
            CREATE SCHEMA reservations AUTHORIZATION hv_migrator; CREATE SCHEMA billing AUTHORIZATION hv_migrator;
            CREATE SCHEMA notifications AUTHORIZATION hv_migrator; CREATE SCHEMA reporting AUTHORIZATION hv_migrator;
            CREATE SCHEMA website AUTHORIZATION hv_migrator;
            GRANT USAGE ON SCHEMA identity, rooms, reservations, billing, notifications, reporting, website TO hv_runtime;
            """, sql)) await provision.ExecuteNonQueryAsync();
        var migrationDb = new NpgsqlConnectionStringBuilder(rootDb) { Username = "hv_migrator", Password = migratorPassword }.ConnectionString;
        var runtimeDb = new NpgsqlConnectionStringBuilder(rootDb) { Username = "hv_runtime", Password = runtimePassword }.ConnectionString;
        await IdentityMigrationTests.MigrateWithHostAsync(migrationDb);
        var accountPassword = $"Hv-{Guid.NewGuid():N}Aa9!";
        await InitialAdministratorTests.RunBootstrap(runtimeDb, accountPassword);
        await using (var privilege = new NpgsqlCommand("SELECT NOT rolsuper AND NOT rolcreatedb AND NOT rolcreaterole FROM pg_roles WHERE rolname='hv_runtime'", sql))
            Assert.Equal(true, await privilege.ExecuteScalarAsync());

        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var san = new SubjectAlternativeNameBuilder(); san.AddIpAddress(IPAddress.Loopback); request.CertificateExtensions.Add(san.Build());
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2), DateTimeOffset.UtcNow.AddHours(1));
        var dir = Directory.CreateTempSubdirectory("hv-p24c5-");
        var ring = Directory.CreateDirectory(Path.Combine(dir.FullName, "keys"));
        var certPassword = Guid.NewGuid().ToString("N");
        var pfx = Path.Combine(dir.FullName, "temporary.pfx");
        await File.WriteAllBytesAsync(pfx, certificate.Export(X509ContentType.Pfx, certPassword));
        System.Diagnostics.Process? host = null;
        var actors = new List<SecurityActor>();
        try
        {
            var port = FreePort();
            var media = Directory.CreateDirectory(Path.Combine(dir.FullName, "media")).FullName;
            host = StartHost(port, pfx, certPassword, ring.FullName, runtimeDb, media, academicDemo: variant.HasValue, redis: redis?.GetConnectionString());
            SecurityActor NewActor(string role)
            {
                var handler = new HttpClientHandler { CookieContainer = new CookieContainer() };
                handler.ServerCertificateCustomValidationCallback = (_, c, _, _) => c?.GetCertHashString() == certificate.GetCertHashString();
                var actor = new SecurityActor(new HttpClient(handler) { BaseAddress = new Uri($"https://127.0.0.1:{port}/api/v1/"), Timeout = TimeSpan.FromSeconds(15) }, role);
                actors.Add(actor); return actor;
            }
            async Task<string> Token(SecurityActor actor) => (await actor.Client.GetFromJsonAsync<JsonElement>("auth/csrf")).GetProperty("requestToken").GetString()!;
            async Task<HttpResponseMessage> Send(SecurityActor actor, HttpMethod method, string path, object body, string? token)
            {
                using var message = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
                if (token is not null) message.Headers.Add("X-CSRF-TOKEN", token);
                return await actor.Client.SendAsync(message);
            }
            async Task Login(SecurityActor actor, string email)
            {
                using var response = await Send(actor, HttpMethod.Post, "auth/login", new { email, password = accountPassword }, await Token(actor));
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), value => value.StartsWith("__Host-hv-session=", StringComparison.Ordinal));
                Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
                Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
                Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
                actor.Token = await Token(actor);
            }
            async Task<long> CountEmail(string email)
            {
                await using var command = new NpgsqlCommand("SELECT count(*) FROM identity.users WHERE normalized_email=@email", sql);
                command.Parameters.AddWithValue("email", email.ToUpperInvariant()); return (long)(await command.ExecuteScalarAsync())!;
            }
            var anonymous = NewActor("ANONYMOUS");
            await WaitReady(anonymous.Client, port, host);
            anonymous.Token = await Token(anonymous);
            var admin = NewActor("ADMIN"); await Login(admin, "admin@example.test");
            var adminId = (await admin.Client.GetFromJsonAsync<JsonElement>("auth/me")).GetProperty("id").GetGuid();
            var customer = NewActor("CUSTOMER");
            var customerEmail = $"customer-{Guid.NewGuid():N}@example.test";
            using (var registration = await Send(customer, HttpMethod.Post, "auth/register", new { name = "Cliente sintético", email = customerEmail, password = accountPassword }, await Token(customer)))
                Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
            await Login(customer, customerEmail);
            var customerId = (await customer.Client.GetFromJsonAsync<JsonElement>("auth/me")).GetProperty("id").GetGuid();
            if (!variant.HasValue)
            {
                using (var logout = await Send(customer, HttpMethod.Post, "auth/logout", new { }, customer.Token)) Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
                using (var afterLogout = await customer.Client.GetAsync("auth/me")) Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
                await Login(customer, customerEmail);
            }
            var workers = new List<SecurityActor>();
            foreach (var role in new[] { "RECEPTIONIST", "HOUSEKEEPING" })
            {
                var email = $"{Guid.NewGuid():N}@example.test";
                using var created = await Send(admin, HttpMethod.Post, "admin/users", new { name = "Trabajador sintético", email, password = accountPassword, role }, admin.Token);
                Assert.Equal(HttpStatusCode.Created, created.StatusCode);
                var worker = NewActor(role); await Login(worker, email); workers.Add(worker);
            }
            if (variant is int run)
            {
                var otherCustomer = NewActor("CUSTOMER");
                var otherEmail = $"second-{Guid.NewGuid():N}@example.test";
                using var registration = await Send(otherCustomer, HttpMethod.Post, "auth/register",
                    new { name = "Segundo cliente", email = otherEmail, password = accountPassword }, await Token(otherCustomer));
                Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
                await Login(otherCustomer, otherEmail);
                var otherWorker = NewActor("HOUSEKEEPING");
                var workerEmail = $"second-worker-{Guid.NewGuid():N}@example.test";
                using var creation = await Send(admin, HttpMethod.Post, "admin/users",
                    new { name = "Segundo trabajador", email = workerEmail, password = accountPassword, role = otherWorker.Role }, admin.Token);
                Assert.Equal(HttpStatusCode.Created, creation.StatusCode);
                await Login(otherWorker, workerEmail);
                await VerifyP24D1(sql, anonymous, admin, workers[0], workers[1], customer, otherCustomer, otherWorker,
                    media, run);
                return;
            }
            var rejectedActors = new[] { anonymous, customer, workers[0], workers[1] };
            async Task<string> WebsiteSnapshot(string table)
            {
                await using var command = new NpgsqlCommand($"SELECT to_jsonb(t)::text FROM website.{table} t", sql);
                return (string)(await command.ExecuteScalarAsync())!;
            }
            var deniedEmail = $"denied-{Guid.NewGuid():N}@example.test";
            var create = new { name = "Cuenta sintética", email = deniedEmail, password = accountPassword, role = "HOUSEKEEPING" };
            var patch = new { active = false, version = 1 };
            async Task<string> Snapshot(string table, Guid id)
            {
                await using var command = new NpgsqlCommand($"SELECT to_jsonb(t)::text FROM {table} t WHERE id=@id", sql);
                command.Parameters.AddWithValue("id", id); return (string)(await command.ExecuteScalarAsync())!;
            }
            var customerBefore = await Snapshot("identity.users", customerId);
            var usersBefore = (long)(await new NpgsqlCommand("SELECT count(*) FROM identity.users", sql).ExecuteScalarAsync())!;
            async Task AssertCustomerUnchanged()
            {
                Assert.True(customerBefore == await Snapshot("identity.users", customerId));
            }
            async Task CheckDeniedMatrix(HttpMethod method, string path, object body, Func<Task> assertUnchanged)
            {
                foreach (var actor in rejectedActors)
                {
                    var expected = actor.Role == "ANONYMOUS" ? HttpStatusCode.Unauthorized : HttpStatusCode.Forbidden;
                    using var denied = await Send(actor, method, path, body, actor.Token);
                    Assert.Equal(expected, denied.StatusCode);
                    await assertUnchanged();
                }
                foreach (var token in new string?[] { null, "invalid" })
                {
                    using var denied = await Send(admin, method, path, body, token);
                    Assert.Equal(HttpStatusCode.BadRequest, denied.StatusCode);
                    await assertUnchanged();
                }
            }
            var generalBefore = await WebsiteSnapshot("site_settings");
            var general = new { name = "Demo", title = "Portada sintética", description = "Prueba académica", version = 1 };
            await CheckDeniedMatrix(HttpMethod.Put, "admin/website/general", general,
                async () => Assert.Equal(generalBefore, await WebsiteSnapshot("site_settings")));
            using (var updatedGeneral = await Send(admin, HttpMethod.Put, "admin/website/general", general, admin.Token))
                Assert.Equal(HttpStatusCode.OK, updatedGeneral.StatusCode);
            Assert.NotEqual(generalBefore, await WebsiteSnapshot("site_settings"));

            var contactBefore = await WebsiteSnapshot("contact_info");
            var contact = new { email = "demo@example.test", locationText = "Lugar sintético", version = 1 };
            await CheckDeniedMatrix(HttpMethod.Put, "admin/website/contact", contact,
                async () => Assert.Equal(contactBefore, await WebsiteSnapshot("contact_info")));
            using (var updatedContact = await Send(admin, HttpMethod.Put, "admin/website/contact", contact, admin.Token))
                Assert.Equal(HttpStatusCode.OK, updatedContact.StatusCode);
            Assert.NotEqual(contactBefore, await WebsiteSnapshot("contact_info"));

            await CheckDeniedMatrix(HttpMethod.Post, "admin/users", create, async () =>
            {
                Assert.Equal(0L, await CountEmail(deniedEmail));
                Assert.Equal(usersBefore, (long)(await new NpgsqlCommand("SELECT count(*) FROM identity.users", sql).ExecuteScalarAsync())!);
            });
            await CheckDeniedMatrix(HttpMethod.Patch, $"admin/users/{customerId:D}", patch, AssertCustomerUnchanged);
            using (var created = await Send(admin, HttpMethod.Post, "admin/users", create, admin.Token)) Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            Assert.Equal(1, await CountEmail(deniedEmail));

            var typeName = "Tipo " + Guid.NewGuid().ToString("N");
            var typeInput = new { name = typeName, description = "Tipo sintético", capacity = 2 };
            async Task AssertNoType()
            {
                await using var command = new NpgsqlCommand("SELECT count(*) FROM rooms.room_types WHERE normalized_name=@name", sql);
                command.Parameters.AddWithValue("name", typeName.ToUpperInvariant()); Assert.Equal(0L, (long)(await command.ExecuteScalarAsync())!);
            }
            await CheckDeniedMatrix(HttpMethod.Post, "admin/room-types", typeInput, AssertNoType);
            Guid typeId;
            using (var createdType = await Send(admin, HttpMethod.Post, "admin/room-types", typeInput, admin.Token))
            { Assert.Equal(HttpStatusCode.Created, createdType.StatusCode); typeId = (await createdType.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid(); }
            async Task AssertVersion(string table, Guid id, long version)
            {
                await using var command = new NpgsqlCommand($"SELECT version FROM rooms.{table} WHERE id=@id", sql);
                command.Parameters.AddWithValue("id", id); Assert.Equal(version, (long)(await command.ExecuteScalarAsync())!);
            }
            var typePatch = new { name = typeName + " actualizado", version = 1 };
            var typeBefore = await Snapshot("rooms.room_types", typeId);
            await CheckDeniedMatrix(HttpMethod.Patch, $"admin/room-types/{typeId:D}", typePatch, async () => Assert.True(typeBefore == await Snapshot("rooms.room_types", typeId)));
            using (var updatedType = await Send(admin, HttpMethod.Patch, $"admin/room-types/{typeId:D}", typePatch, admin.Token)) Assert.Equal(HttpStatusCode.OK, updatedType.StatusCode);
            await AssertVersion("room_types", typeId, 2);

            var roomNumber = Guid.NewGuid().ToString("N")[..8];
            var roomInput = new { number = roomNumber, typeId, capacity = 2, initialCleaning = "LIMPIA", inspectionConfirmed = true };
            async Task AssertNoRoom()
            {
                await using var command = new NpgsqlCommand("SELECT count(*) FROM rooms.rooms WHERE normalized_number=@number", sql);
                command.Parameters.AddWithValue("number", roomNumber.ToUpperInvariant()); Assert.Equal(0L, (long)(await command.ExecuteScalarAsync())!);
            }
            await CheckDeniedMatrix(HttpMethod.Post, "admin/rooms", roomInput, AssertNoRoom);
            Guid roomId;
            using (var createdRoom = await Send(admin, HttpMethod.Post, "admin/rooms", roomInput, admin.Token))
            { Assert.Equal(HttpStatusCode.Created, createdRoom.StatusCode); roomId = (await createdRoom.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid(); }
            var roomPatch = new { number = roomNumber + "X", version = 1 };
            var roomBefore = await Snapshot("rooms.rooms", roomId);
            await CheckDeniedMatrix(HttpMethod.Patch, $"admin/rooms/{roomId:D}", roomPatch, async () => Assert.True(roomBefore == await Snapshot("rooms.rooms", roomId)));
            using (var updatedRoom = await Send(admin, HttpMethod.Patch, $"admin/rooms/{roomId:D}", roomPatch, admin.Token)) Assert.Equal(HttpStatusCode.OK, updatedRoom.StatusCode);
            await AssertVersion("rooms", roomId, 2);

            using (var updated = await Send(admin, HttpMethod.Patch, $"admin/users/{customerId:D}", patch, admin.Token)) Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
            await using (var state = new NpgsqlCommand("SELECT NOT active AND version=2 FROM identity.users WHERE id=@id", sql))
            { state.Parameters.AddWithValue("id", customerId); Assert.Equal(true, await state.ExecuteScalarAsync()); }
            Assert.Equal(HttpStatusCode.Unauthorized, (await customer.Client.GetAsync("auth/me")).StatusCode);
            await using (var revoked = new NpgsqlCommand("SELECT count(*) FROM identity.sessions WHERE user_id=@id AND revoked_at IS NULL", sql))
            { revoked.Parameters.AddWithValue("id", customerId); Assert.Equal(0L, (long)(await revoked.ExecuteScalarAsync())!); }

            using (var denied = await Send(anonymous, HttpMethod.Post, "auth/logout", new { }, anonymous.Token)) Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
            foreach (var token in new string?[] { null, "invalid" })
            {
                using var denied = await Send(admin, HttpMethod.Post, "auth/logout", new { }, token);
                Assert.Equal(HttpStatusCode.BadRequest, denied.StatusCode);
                Assert.Equal(HttpStatusCode.OK, (await admin.Client.GetAsync("auth/me")).StatusCode);
                await using var active = new NpgsqlCommand("SELECT count(*) FROM identity.sessions WHERE user_id=@id AND revoked_at IS NULL", sql);
                active.Parameters.AddWithValue("id", adminId); Assert.Equal(1L, (long)(await active.ExecuteScalarAsync())!);
            }
            foreach (var actor in new[] { admin, workers[0], workers[1] })
            {
                using var logout = await Send(actor, HttpMethod.Post, "auth/logout", new { }, actor.Token);
                Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
                Assert.Equal(HttpStatusCode.Unauthorized, (await actor.Client.GetAsync("auth/me")).StatusCode);
            }
            await using (var revoked = new NpgsqlCommand("SELECT count(*) FROM identity.sessions WHERE user_id=@id AND revoked_at IS NULL", sql))
            { revoked.Parameters.AddWithValue("id", adminId); Assert.Equal(0L, (long)(await revoked.ExecuteScalarAsync())!); }
        }
        finally
        {
            foreach (var actor in actors) actor.Dispose();
            Stop(host);
            dir.Delete(true);
        }
    }
}
