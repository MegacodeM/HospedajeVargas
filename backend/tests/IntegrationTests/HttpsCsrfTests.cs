using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Xunit;
using Testcontainers.PostgreSql;
using Npgsql;
using Hv.Identity.Contracts;
using Hv.Identity.Application;
using Hv.Identity.Infrastructure;
using Hv.Identity.Domain;
using Hv.Reporting.Infrastructure;
using Hv.Reporting.Contracts;
using Hv.BuildingBlocks.Time;
using HospedajeVargas.Api.Orchestration;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Hv.IntegrationTests;

public sealed partial class HttpsCsrfTests
{
    [Fact]
    public async Task Ep07_and_authentication_endpoints_use_postgres_sessions_csrf_and_audit()
    {
        await using var postgres = new PostgreSqlBuilder().WithImage("postgres:18.1")
            .WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(create => { foreach (var bindings in create.HostConfig.PortBindings.Values) foreach (var binding in bindings) binding.HostIP = "127.0.0.1"; }).Build();
        await postgres.StartAsync();
        var db = postgres.GetConnectionString();
        await IdentityMigrationTests.MigrateWithHostAsync(db);
        var adminPassword = Guid.NewGuid().ToString("N");
        await InitialAdministratorTests.RunBootstrap(db, adminPassword);
        var dir = Path.Combine(Path.GetTempPath(), "hv-csrf-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var ring = Directory.CreateDirectory(Path.Combine(dir, "data-protection-keys"));
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var san = new SubjectAlternativeNameBuilder(); san.AddIpAddress(IPAddress.Loopback); request.CertificateExtensions.Add(san.Build());
        using var cert = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2), DateTimeOffset.UtcNow.AddHours(1));
        var password = Guid.NewGuid().ToString("N");
        var pfx = Path.Combine(dir, "temporary.pfx");
        await File.WriteAllBytesAsync(pfx, cert.Export(X509ContentType.Pfx, password));
        Process? host = null;
        Process? replica = null;
        try
        {
            using var handler = new HttpClientHandler { CookieContainer = new CookieContainer() };
            handler.ServerCertificateCustomValidationCallback = (_, certificate, _, _) => certificate?.GetCertHashString() == cert.GetCertHashString();
            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) };
            var port = FreePort();
            host = StartHost(port, pfx, password, ring.FullName, db);
            await WaitReady(client, port, host);
            var baseUrl = $"https://127.0.0.1:{port}/api/v1/auth";
            var usersUrl = $"https://127.0.0.1:{port}/api/v1/admin/users";
            async Task<HttpResponseMessage> Patch(Guid id, object body, string? csrf)
            {
                using var msg = new HttpRequestMessage(HttpMethod.Patch, usersUrl + "/" + id) { Content = JsonContent.Create(body) };
                if (csrf is not null) msg.Headers.Add("X-CSRF-TOKEN", csrf);
                return await client.SendAsync(msg);
            }
            using (var anonymous = await client.GetAsync(usersUrl)) Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
            async Task<string> Csrf() => (await client.GetFromJsonAsync<JsonElement>(baseUrl + "/csrf")).GetProperty("requestToken").GetString()!;
            async Task<HttpResponseMessage> Post(string path, object body, string? token)
            {
                using var msg = new HttpRequestMessage(HttpMethod.Post, baseUrl + path) { Content = JsonContent.Create(body) };
                if (token is not null) msg.Headers.Add("X-CSRF-TOKEN", token);
                return await client.SendAsync(msg);
            }
            var token = await Csrf();
            using (var denied = await Patch(Guid.NewGuid(), new { active = false, version = 1 }, token)) Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
            using (var anonymousCreate = new HttpRequestMessage(HttpMethod.Post, usersUrl) { Content = JsonContent.Create(new { name = "Ejemplo", email = "anonymous@example.test", password = "contraseña sintética segura", role = "ADMIN" }) })
            {
                anonymousCreate.Headers.Add("X-CSRF-TOKEN", token);
                using var denied = await client.SendAsync(anonymousCreate);
                Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
            }
            var email = $"{Guid.NewGuid():N}@example.test";
            var pass = "frase sintética para prueba";
            using (var noCsrf = await Post("/register", new { name = "Cliente sintético", email, password = pass }, null)) Assert.Equal(HttpStatusCode.BadRequest, noCsrf.StatusCode);
            await using (var failureDb = new NpgsqlConnection(db))
            {
                await failureDb.OpenAsync();
                await using (var inject = new NpgsqlCommand("CREATE FUNCTION reporting.test_audit_failure() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'synthetic audit failure'; END $$; CREATE TRIGGER test_audit_failure BEFORE INSERT ON reporting.audit_entries FOR EACH ROW EXECUTE FUNCTION reporting.test_audit_failure()", failureDb)) await inject.ExecuteNonQueryAsync();
                using (var failed = await Post("/register", new { name = "Reversión sintética", email = "rollback@example.test", password = pass }, token)) Assert.Equal(HttpStatusCode.ServiceUnavailable, failed.StatusCode);
                await using (var check = new NpgsqlCommand("SELECT count(*) FROM identity.users WHERE normalized_email='ROLLBACK@EXAMPLE.TEST'", failureDb)) Assert.Equal(0L, (long)(await check.ExecuteScalarAsync())!);
                await using (var remove = new NpgsqlCommand("DROP TRIGGER test_audit_failure ON reporting.audit_entries; DROP FUNCTION reporting.test_audit_failure()", failureDb)) await remove.ExecuteNonQueryAsync();
            }
            using (var invalidRegistration = await Post("/register", new { name = "Cliente sintético", email = "incorrecto", password = pass }, token)) Assert.Equal(HttpStatusCode.BadRequest, invalidRegistration.StatusCode);
            using (var invalidEmail = await Post("/login", new { email = "incorrecto", password = pass }, token)) Assert.Equal(HttpStatusCode.Unauthorized, invalidEmail.StatusCode);
            using (var registered = await Post("/register", new { name = "Cliente sintético", email, password = pass }, token))
            {
                Assert.Equal(HttpStatusCode.Created, registered.StatusCode);
                Assert.Equal("CUSTOMER", (await registered.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("role").GetString());
            }
            using (var duplicate = await Post("/register", new { name = "Cliente sintético", email, password = pass }, token)) Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
            using (var escalation = await Post("/register", new { name = "Intruso sintético", email = "extra@example.test", password = pass, role = "ADMIN" }, token)) Assert.Equal(HttpStatusCode.BadRequest, escalation.StatusCode);
            using (var invalid = await Post("/login", new { email, password = "contraseña sintética incorrecta" }, token))
            {
                Assert.Equal(HttpStatusCode.Unauthorized, invalid.StatusCode);
                Assert.Equal("INVALID_CREDENTIALS", (await invalid.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
            }
            for (var i = 0; i < 5; i++) { using var bad = await Post("/login", new { email = "ausente@example.test", password = pass }, token); Assert.Equal(HttpStatusCode.Unauthorized, bad.StatusCode); }
            using (var blocked = await Post("/login", new { email = "ausente@example.test", password = pass }, token)) Assert.Equal((HttpStatusCode)429, blocked.StatusCode);
            using (var login = await Post("/login", new { email, password = pass, returnPath = "/reservar" }, token))
            {
                Assert.Equal(HttpStatusCode.OK, login.StatusCode);
                var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie"));
                Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
                Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
            }
            using (var me = await client.GetAsync(baseUrl + "/me")) Assert.Equal(HttpStatusCode.OK, me.StatusCode);
            using (var forbidden = await client.GetAsync(usersUrl)) Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
            var customerToken = await Csrf();
            using (var denied = await Patch(Guid.NewGuid(), new { active = false, version = 1 }, customerToken)) Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
            using (var forbiddenCreate = new HttpRequestMessage(HttpMethod.Post, usersUrl) { Content = JsonContent.Create(new { name = "Ejemplo", email = "denied@example.test", password = pass, role = "ADMIN" }) })
            {
                forbiddenCreate.Headers.Add("X-CSRF-TOKEN", customerToken);
                using var denied = await client.SendAsync(forbiddenCreate);
                Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
            }
            var replicaPort = FreePort();
            replica = StartHost(replicaPort, pfx, password, ring.FullName, db);
            await WaitReady(client, replicaPort, replica);
            using (var replicaMe = await client.GetAsync($"https://127.0.0.1:{replicaPort}/api/v1/auth/me")) Assert.Equal(HttpStatusCode.OK, replicaMe.StatusCode);
            using (var replicaForbidden = await client.GetAsync($"https://127.0.0.1:{replicaPort}/api/v1/admin/users")) Assert.Equal(HttpStatusCode.Forbidden, replicaForbidden.StatusCode);
            using (var replicaMissingCsrf = new HttpRequestMessage(HttpMethod.Post, $"https://127.0.0.1:{replicaPort}/api/v1/auth/logout") { Content = JsonContent.Create(new { }) })
            using (var denied = await client.SendAsync(replicaMissingCsrf)) Assert.Equal(HttpStatusCode.BadRequest, denied.StatusCode);
            using (var replicaInvalidCsrf = new HttpRequestMessage(HttpMethod.Post, $"https://127.0.0.1:{replicaPort}/api/v1/auth/logout") { Content = JsonContent.Create(new { }) })
            {
                replicaInvalidCsrf.Headers.Add("X-CSRF-TOKEN", "invalid");
                using var denied = await client.SendAsync(replicaInvalidCsrf);
                Assert.Equal(HttpStatusCode.BadRequest, denied.StatusCode);
            }
            using (var stillAuthenticated = await client.GetAsync(baseUrl + "/me")) Assert.Equal(HttpStatusCode.OK, stillAuthenticated.StatusCode);
            await using (var expiryConnection = new NpgsqlConnection(db))
            {
                await expiryConnection.OpenAsync();
                await using (var expire = new NpgsqlCommand("UPDATE identity.sessions SET created_at=clock_timestamp()-interval '2 hours', last_seen_at=clock_timestamp()-interval '31 minutes'", expiryConnection)) await expire.ExecuteNonQueryAsync();
                using (var expired = await client.GetAsync(baseUrl + "/me")) Assert.Equal(HttpStatusCode.Unauthorized, expired.StatusCode);
                await using (var restore = new NpgsqlCommand("UPDATE identity.sessions SET created_at=clock_timestamp(), last_seen_at=clock_timestamp()", expiryConnection)) await restore.ExecuteNonQueryAsync();
            }
            using (var oldToken = await Post("/logout", new { }, token)) Assert.Equal(HttpStatusCode.BadRequest, oldToken.StatusCode);
            token = await Csrf();
            var savedCookie = handler.CookieContainer.GetCookies(new Uri(baseUrl))["__Host-hv-session"]!.Value;
            using (var logout = await Post("/logout", new { }, token)) Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
            using (var afterLogout = await Post("/register", new { name = "Cliente sintético", email = "postlogout@example.test", password = pass }, token)) Assert.Equal(HttpStatusCode.BadRequest, afterLogout.StatusCode);
            handler.CookieContainer.Add(new Uri(baseUrl), new Cookie("__Host-hv-session", savedCookie, "/") { Secure = true, HttpOnly = true });
            using (var revoked = await client.GetAsync(baseUrl + "/me")) Assert.Equal(HttpStatusCode.Unauthorized, revoked.StatusCode);
            using (var revokedReplica = await client.GetAsync($"https://127.0.0.1:{replicaPort}/api/v1/auth/me")) Assert.Equal(HttpStatusCode.Unauthorized, revokedReplica.StatusCode);
            token = await Csrf();
            using (var stale = await Post("/logout", new { }, token)) Assert.Equal(HttpStatusCode.Unauthorized, stale.StatusCode);
            using (var adminLogin = await Post("/login", new { email = "admin@example.test", password = adminPassword }, token)) Assert.Equal(HttpStatusCode.OK, adminLogin.StatusCode);
            token = await Csrf();
            Guid adminId;
            using (var me = await client.GetAsync(baseUrl + "/me")) adminId = (await me.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
            using (var missingCsrf = await Patch(adminId, new { active = false, version = 1 }, null)) Assert.Equal(HttpStatusCode.BadRequest, missingCsrf.StatusCode);
            using (var lastAdmin = await Patch(adminId, new { active = false, version = 1 }, token)) Assert.Equal(HttpStatusCode.Conflict, lastAdmin.StatusCode);
            async Task<HttpResponseMessage> CreateWorker(object body, string? csrf)
            {
                using var msg = new HttpRequestMessage(HttpMethod.Post, usersUrl) { Content = JsonContent.Create(body) };
                if (csrf is not null) msg.Headers.Add("X-CSRF-TOKEN", csrf);
                return await client.SendAsync(msg);
            }
            var worker = new { name = "Trabajador sintético", email = "worker@example.test", password = pass, role = "HOUSEKEEPING" };
            using (var noToken = await CreateWorker(worker, null)) Assert.Equal(HttpStatusCode.BadRequest, noToken.StatusCode);
            using (var wrongRole = await CreateWorker(new { name = "Ejemplo", email = "invalid@example.test", password = pass, role = "CUSTOMER" }, token)) Assert.Equal(HttpStatusCode.BadRequest, wrongRole.StatusCode);
            Guid workerId;
            using (var createdWorker = await CreateWorker(worker, token))
            {
                Assert.Equal(HttpStatusCode.Created, createdWorker.StatusCode);
                var result = await createdWorker.Content.ReadFromJsonAsync<JsonElement>();
                Assert.Equal("HOUSEKEEPING", result.GetProperty("role").GetString());
                workerId = result.GetProperty("id").GetGuid();
                Assert.False(result.TryGetProperty("password", out _));
            }
            using (var duplicateWorker = await CreateWorker(worker, token)) Assert.Equal(HttpStatusCode.Conflict, duplicateWorker.StatusCode);
            using (var adminUsers = await client.GetAsync(usersUrl + "?role=CUSTOMER&page=1&pageSize=20"))
            {
                Assert.Equal(HttpStatusCode.OK, adminUsers.StatusCode);
                Assert.Equal(1, (await adminUsers.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("total").GetInt32());
            }
            await using var connection = new NpgsqlConnection(db); await connection.OpenAsync();
            Guid adminSession;
            await using (var lookupSession = new NpgsqlCommand("SELECT id FROM identity.sessions WHERE user_id=@id AND revoked_at IS NULL ORDER BY created_at DESC LIMIT 1", connection))
            {
                lookupSession.Parameters.AddWithValue("id", adminId); adminSession = (Guid)(await lookupSession.ExecuteScalarAsync())!;
            }
            await using (var fixtureConnection = new NpgsqlConnection(db))
            {
                var identity = new IdentityDbContext(new DbContextOptionsBuilder<IdentityDbContext>().UseNpgsql(fixtureConnection).Options);
                var reporting = new ReportingDbContext(new DbContextOptionsBuilder<ReportingDbContext>().UseNpgsql(fixtureConnection).Options);
                await using (identity)
                await using (reporting)
                {
                    var infra = new AuthenticationInfrastructure(fixtureConnection, identity, reporting, new AuditWriter(reporting, new SystemClock(TimeProvider.System), NullLogger<AuditWriter>.Instance));
                    var fixture = new WorkerTasksFixture { HasTasks = true };
                    var facade = new IdentityFacade(new AuthenticationStore(identity), new SessionValidator(new AuthenticationStore(identity)), infra, infra, new PasswordHasher<HvUser>(), fixture, null!);
                    Assert.Equal(409, (await facade.UpdateUserAsync(adminId, adminSession, workerId, Guid.NewGuid(), new UpdateUser(false, null, 1))).Status);
                    identity.ChangeTracker.Clear();
                    fixture.HasTasks = false;
                    Assert.Equal(200, (await facade.UpdateUserAsync(adminId, adminSession, workerId, Guid.NewGuid(), new UpdateUser(false, null, 1))).Status);
                }
            }
            Guid customerId;
            await using (var lookup = new NpgsqlCommand("SELECT id FROM identity.users WHERE normalized_email=@email", connection))
            {
                lookup.Parameters.AddWithValue("email", email.ToUpperInvariant()); customerId = (Guid)(await lookup.ExecuteScalarAsync())!;
            }
            var customerSession = Guid.NewGuid();
            await using (var insertSession = new NpgsqlCommand("INSERT INTO identity.sessions(id,user_id,created_at,last_seen_at,role_version) VALUES (@session,@user,clock_timestamp(),clock_timestamp(),1)", connection))
            { insertSession.Parameters.AddWithValue("session", customerSession); insertSession.Parameters.AddWithValue("user", customerId); await insertSession.ExecuteNonQueryAsync(); }
            using (var forbiddenConversion = await Patch(customerId, new { role = "ADMIN", version = 1 }, token)) Assert.Equal(HttpStatusCode.Conflict, forbiddenConversion.StatusCode);
            using (var changed = await Patch(customerId, new { active = false, version = 1 }, token))
            {
                Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
                Assert.Equal(2, (await changed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("version").GetInt64());
            }
            using (var staleVersion = await Patch(customerId, new { active = true, version = 1 }, token)) Assert.Equal(HttpStatusCode.Conflict, staleVersion.StatusCode);
            await using (var revokedSession = new NpgsqlCommand("SELECT revoked_at IS NOT NULL FROM identity.sessions WHERE id=@id", connection))
            { revokedSession.Parameters.AddWithValue("id", customerSession); Assert.Equal(true, await revokedSession.ExecuteScalarAsync()); }
            await using (var inject = new NpgsqlCommand("CREATE FUNCTION reporting.test_ep07_failure() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'synthetic audit failure'; END $$; CREATE TRIGGER test_ep07_failure BEFORE INSERT ON reporting.audit_entries FOR EACH ROW EXECUTE FUNCTION reporting.test_ep07_failure()", connection)) await inject.ExecuteNonQueryAsync();
            using (var rollback = await Patch(customerId, new { active = true, version = 2 }, token)) Assert.Equal(HttpStatusCode.ServiceUnavailable, rollback.StatusCode);
            await using (var check = new NpgsqlCommand("SELECT count(*) FROM identity.users WHERE id=@id AND NOT active AND version=2", connection))
            { check.Parameters.AddWithValue("id", customerId); Assert.Equal(1L, (long)(await check.ExecuteScalarAsync())!); }
            await using (var remove = new NpgsqlCommand("DROP TRIGGER test_ep07_failure ON reporting.audit_entries; DROP FUNCTION reporting.test_ep07_failure()", connection)) await remove.ExecuteNonQueryAsync();
            await using (var changedAudit = new NpgsqlCommand("SELECT count(*) FROM reporting.audit_entries WHERE resource_id=@id AND role='ADMIN' AND outcome='SUCCESS'", connection))
            {
                changedAudit.Parameters.AddWithValue("id", customerId); Assert.Equal(1L, (long)(await changedAudit.ExecuteScalarAsync())!);
            }
            using var separateHandler = new HttpClientHandler { CookieContainer = new CookieContainer() };
            separateHandler.ServerCertificateCustomValidationCallback = (_, certificate, _, _) => certificate?.GetCertHashString() == cert.GetCertHashString();
            using var separateClient = new HttpClient(separateHandler) { Timeout = TimeSpan.FromSeconds(15) };
            var separateToken = (await separateClient.GetFromJsonAsync<JsonElement>(baseUrl + "/csrf")).GetProperty("requestToken").GetString()!;
            using (var disabledLogin = new HttpRequestMessage(HttpMethod.Post, baseUrl + "/login") { Content = JsonContent.Create(new { email, password = pass }) })
            {
                disabledLogin.Headers.Add("X-CSRF-TOKEN", separateToken);
                using var denied = await separateClient.SendAsync(disabledLogin);
                Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
            }
            using (var receptionist = await CreateWorker(new { name = "Recepcionista sintético", email = "reception@example.test", password = pass, role = "RECEPTIONIST" }, token)) Assert.Equal(HttpStatusCode.Created, receptionist.StatusCode);
            using (var receptionistLogin = new HttpRequestMessage(HttpMethod.Post, baseUrl + "/login") { Content = JsonContent.Create(new { email = "reception@example.test", password = pass }) })
            {
                receptionistLogin.Headers.Add("X-CSRF-TOKEN", separateToken);
                using var logged = await separateClient.SendAsync(receptionistLogin);
                Assert.Equal(HttpStatusCode.OK, logged.StatusCode);
            }
            separateToken = (await separateClient.GetFromJsonAsync<JsonElement>(baseUrl + "/csrf")).GetProperty("requestToken").GetString()!;
            using (var forbiddenAdmin = new HttpRequestMessage(HttpMethod.Post, usersUrl) { Content = JsonContent.Create(new { name = "Intento sintético", email = "denied-admin@example.test", password = pass, role = "ADMIN" }) })
            {
                forbiddenAdmin.Headers.Add("X-CSRF-TOKEN", separateToken);
                using var denied = await separateClient.SendAsync(forbiddenAdmin);
                Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
            }
            await using (var staffAudit = new NpgsqlCommand("SELECT count(*) FROM reporting.audit_entries WHERE resource_id=@id AND role='ADMIN' AND outcome='SUCCESS'", connection))
            {
                staffAudit.Parameters.AddWithValue("id", workerId);
                Assert.Equal(2L, (long)(await staffAudit.ExecuteScalarAsync())!);
            }
            await using var audit = new NpgsqlCommand("SELECT count(*) FROM reporting.audit_entries WHERE outcome='SUCCESS'", connection);
            Assert.True((long)(await audit.ExecuteScalarAsync())! >= 3);
            await using var rejected = new NpgsqlCommand("SELECT count(*) FROM reporting.audit_entries WHERE outcome='REJECTED'", connection);
            Assert.True((long)(await rejected.ExecuteScalarAsync())! >= 7);
            Guid otherAdmin;
            using (var created = await CreateWorker(new { name = "Segundo administrador", email = "admin2@example.test", password = pass, role = "ADMIN" }, token))
            { Assert.Equal(HttpStatusCode.Created, created.StatusCode); otherAdmin = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid(); }
            var raceApplication = "hv-guard-test-" + Guid.NewGuid().ToString("N");
            var raceDb = new NpgsqlConnectionStringBuilder(db) { ApplicationName = raceApplication }.ConnectionString;
            async Task<UserUpdateResult> RaceUpdate(Guid target, UpdateUser update)
            {
                await using var conn = new NpgsqlConnection(raceDb);
                await using var identity = new IdentityDbContext(new DbContextOptionsBuilder<IdentityDbContext>().UseNpgsql(conn).Options);
                await using var reporting = new ReportingDbContext(new DbContextOptionsBuilder<ReportingDbContext>().UseNpgsql(conn).Options);
                var infra = new AuthenticationInfrastructure(conn, identity, reporting, new AuditWriter(reporting, new SystemClock(TimeProvider.System), NullLogger<AuditWriter>.Instance));
                var facade = new IdentityFacade(new AuthenticationStore(identity), new SessionValidator(new AuthenticationStore(identity)), infra, infra, new PasswordHasher<HvUser>(), new WorkerTasksFixture(), null!);
                return await facade.UpdateUserAsync(adminId, adminSession, target, Guid.NewGuid(), update);
            }
            await using var guardConnection = new NpgsqlConnection(db);
            await guardConnection.OpenAsync();
            await using var guardTransaction = await guardConnection.BeginTransactionAsync();
            await using (var guard = new NpgsqlCommand("SELECT id FROM identity.admin_guard WHERE id=1 FOR UPDATE", guardConnection, guardTransaction)) await guard.ExecuteScalarAsync();
            var firstRace = RaceUpdate(adminId, new UpdateUser(false, null, 1));
            var secondRace = RaceUpdate(otherAdmin, new UpdateUser(null, "RECEPTIONIST", 1));
            var blockedCount = 0L;
            for (var attempt = 0; attempt < 100 && blockedCount < 2; attempt++)
            {
                await using var waiting = new NpgsqlCommand("SELECT count(*) FROM pg_stat_activity WHERE application_name=@app AND wait_event_type='Lock' AND cardinality(pg_blocking_pids(pid)) > 0", connection);
                waiting.Parameters.AddWithValue("app", raceApplication);
                blockedCount = (long)(await waiting.ExecuteScalarAsync())!;
                if (blockedCount < 2) await Task.Delay(100);
            }
            await guardTransaction.CommitAsync();
            Assert.Equal(2L, blockedCount);
            var race = await Task.WhenAll(firstRace, secondRace);
            Assert.Single(race, response => response.Status == 200);
            Assert.Contains(race, response => response.Status is 409 or 401);
            await using (var remaining = new NpgsqlCommand("SELECT count(*) FROM identity.users u JOIN identity.user_roles ur ON ur.user_id=u.id JOIN identity.roles r ON r.id=ur.role_id WHERE u.active AND r.name='ADMIN'", connection))
                Assert.Equal(1L, (long)(await remaining.ExecuteScalarAsync())!);
        }
        finally
        {
            Stop(replica); Stop(host);
            var resolved = Path.GetFullPath(dir);
            if (!resolved.StartsWith(Path.GetFullPath(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(resolved).StartsWith("hv-csrf-", StringComparison.Ordinal)) throw new InvalidOperationException("Directorio temporal de prueba no válido.");
            Directory.Delete(resolved, true);
        }
    }
    private sealed class WorkerTasksFixture : IWorkerTaskQuery
    {
        public bool HasTasks { get; set; }
        public Task<bool?> HasOpenTasksAsync(Guid workerId, CancellationToken cancellationToken = default) => Task.FromResult<bool?>(HasTasks);
    }
    [Fact]
    public async Task Https_token_is_accepted_by_second_instance_with_shared_encrypted_key_ring()
    {
        var dir = Path.Combine(Path.GetTempPath(), "hv-csrf-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var ring = Directory.CreateDirectory(Path.Combine(dir, "data-protection-keys"));
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var san = new SubjectAlternativeNameBuilder();
        san.AddIpAddress(IPAddress.Loopback);
        request.CertificateExtensions.Add(san.Build());
        using var cert = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2), DateTimeOffset.UtcNow.AddHours(1));
        var password = Guid.NewGuid().ToString("N");
        var pfx = Path.Combine(dir, "temporary.pfx");
        await File.WriteAllBytesAsync(pfx, cert.Export(X509ContentType.Pfx, password));
        Process? first = null;
        Process? second = null;
        try
        {
            using var handler = new HttpClientHandler { UseCookies = false };
            handler.ServerCertificateCustomValidationCallback = (_, certificate, _, _) => certificate?.GetCertHashString() == cert.GetCertHashString();
            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(3) };
            var firstPort = FreePort();
            first = StartHost(firstPort, pfx, password, ring.FullName);
            await WaitReady(client, firstPort, first);
            using var response = await client.GetAsync($"https://127.0.0.1:{firstPort}/api/v1/auth/csrf");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("no-store", response.Headers.CacheControl!.ToString());
            var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
            Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
            var token = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("requestToken").GetString();
            Assert.False(string.IsNullOrEmpty(token));
            Assert.Contains("encryptedSecret", await File.ReadAllTextAsync(Assert.Single(Directory.GetFiles(ring.FullName, "*.xml"))));
            using (var noDb = await client.GetAsync($"https://127.0.0.1:{firstPort}/api/v1/auth/me")) Assert.Equal(HttpStatusCode.ServiceUnavailable, noDb.StatusCode);
            using (var noDbCookie = new HttpRequestMessage(HttpMethod.Get, $"https://127.0.0.1:{firstPort}/api/v1/auth/csrf"))
            {
                noDbCookie.Headers.Add("Cookie", "__Host-hv-session=invalid");
                using var noDbResult = await client.SendAsync(noDbCookie);
                Assert.Equal(HttpStatusCode.ServiceUnavailable, noDbResult.StatusCode);
            }

            var secondPort = FreePort();
            second = StartHost(secondPort, pfx, password, ring.FullName);
            await WaitReady(client, secondPort, second);
            foreach (var method in new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Patch, HttpMethod.Delete })
            {
                Assert.Equal(HttpStatusCode.BadRequest, await Send(client, secondPort, method, null, null));
                Assert.Equal(HttpStatusCode.BadRequest, await Send(client, secondPort, method, cookie.Split(';')[0], "invalid"));
                Assert.Equal(HttpStatusCode.NotFound, await Send(client, secondPort, method, cookie.Split(';')[0], token));
            }
        }
        finally
        {
            Stop(first); Stop(second);
            var expectedRoot = Path.GetFullPath(Path.GetTempPath());
            var resolved = Path.GetFullPath(dir);
            if (!resolved.StartsWith(expectedRoot, StringComparison.OrdinalIgnoreCase) ||
                !Path.GetFileName(resolved).StartsWith("hv-csrf-", StringComparison.Ordinal))
                throw new InvalidOperationException("Directorio temporal de prueba no válido.");
            Directory.Delete(resolved, true);
        }
    }

    private static async Task<HttpStatusCode> Send(HttpClient client, int port, HttpMethod method, string? cookie, string? token)
    {
        using var request = new HttpRequestMessage(method, $"https://127.0.0.1:{port}/api/v1/nonexistent");
        if (cookie is not null) request.Headers.Add("Cookie", cookie);
        if (token is not null) request.Headers.Add("X-CSRF-TOKEN", token);
        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }

    private static Process StartHost(int port, string pfx, string password, string ring, string? connectionString = null, string? mediaDirectory = null, bool academicDemo = false, string? redis = null)
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "HospedajeVargas.sln"))) root = root.Parent;
        Assert.NotNull(root);
        var dll = Path.Combine(root.FullName, "src", "HospedajeVargas.Api", "bin", "Debug", "net10.0", "HospedajeVargas.Api.dll");
        var start = new ProcessStartInfo("dotnet") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = root.FullName };
        start.ArgumentList.Add(dll);
        start.Environment["ASPNETCORE_URLS"] = $"https://127.0.0.1:{port}";
        start.Environment["Kestrel__Certificates__Default__Path"] = pfx;
        start.Environment["Kestrel__Certificates__Default__Password"] = password;
        start.Environment["DataProtection__KeyDirectory"] = ring;
        start.Environment["DataProtection__CertificatePath"] = pfx;
        start.Environment["DataProtection__CertificatePassword"] = password;
        start.Environment["Logging__LogLevel__Default"] = "Warning";
        if(academicDemo) start.Environment["Billing__AcademicDemoEnabled"]="true";
        if(mediaDirectory!=null) start.Environment["Website__MediaDirectory"]=mediaDirectory;
        if(redis!=null) start.Environment["ConnectionStrings__Redis"]=redis;
        if (connectionString is not null)
        {
            start.Environment["ConnectionStrings__Database"] = connectionString;
            start.Environment["Identity__ThrottleKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        }
        return Process.Start(start)!;
    }

    private static async Task WaitReady(HttpClient client, int port, Process process)
    {
        for (var i = 0; i < 60; i++)
        {
            if (process.HasExited) throw new InvalidOperationException($"Test host terminated with code {process.ExitCode}.");
            try { using var response = await client.GetAsync($"https://127.0.0.1:{port}/health"); if (response.IsSuccessStatusCode) return; }
            catch (HttpRequestException) { }
            await Task.Delay(200);
        }
        throw new TimeoutException("Test host did not become ready.");
    }

    private static int FreePort() { using var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start(); return ((IPEndPoint)listener.LocalEndpoint).Port; }
    private static void Stop(Process? process) { if (process is null) return; if (!process.HasExited) { process.Kill(true); process.WaitForExit(); } process.Dispose(); }
}
