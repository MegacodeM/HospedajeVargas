using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Hv.Rooms.Infrastructure;
using Hv.Website.Infrastructure;
using Hv.Website.Contracts;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SkiaSharp;
using Testcontainers.PostgreSql;
using Xunit;

namespace Hv.IntegrationTests;

public sealed partial class HttpsCsrfTests
{
    [Fact]
    public async Task WebsiteContent_migrations_publication_consent_and_shared_media()
    {
        await using var pg = new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c => { foreach (var ports in c.HostConfig.PortBindings.Values) foreach (var p in ports) p.HostIP = "127.0.0.1"; }).Build();
        await pg.StartAsync();
        var db = pg.GetConnectionString();
        await using var sql = new NpgsqlConnection(db);
        await sql.OpenAsync();
        async Task<object?> Scalar(string query) { await using var cmd = new NpgsqlCommand(query, sql); return await cmd.ExecuteScalarAsync(); }
        await Scalar("CREATE DATABASE hv_website_fresh");
        var fresh = new NpgsqlConnectionStringBuilder(db) { Database = "hv_website_fresh" }.ConnectionString;
        await IdentityMigrationTests.MigrateWithHostAsync(fresh);
        await using (var empty = new NpgsqlConnection(fresh))
        {
            await empty.OpenAsync();
            await using var count = new NpgsqlCommand("SELECT count(*) FROM pg_tables WHERE schemaname='website' AND tablename IN ('media','site_settings','services','contact_info','policies','policy_texts')", empty);
            Assert.Equal(6L, await count.ExecuteScalarAsync());
        }
        await MigrateT05Async(db);
        await using (var rooms = new InventoryDb(new DbContextOptionsBuilder<InventoryDb>().UseNpgsql(db, o => o.MigrationsHistoryTable("__inventory_migrations", "rooms")).Options))
            await rooms.Database.MigrateAsync();
        await Scalar("UPDATE website.projection_versions SET version=17 WHERE name='website'");
        var prior = await Scalar("SELECT 'website.outbox_events'::regclass::oid");
        await IdentityMigrationTests.MigrateWithHostAsync(db);
        Assert.Equal(prior, await Scalar("SELECT 'website.outbox_events'::regclass::oid"));
        Assert.Equal(17L, await Scalar("SELECT version FROM website.projection_versions WHERE name='website'"));
        var password = Guid.NewGuid().ToString("N");
        await InitialAdministratorTests.RunBootstrap(db, password);
        using var rsa = RSA.Create(2048);
        var csr = new CertificateRequest("CN=localhost", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var cert = csr.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2), DateTimeOffset.UtcNow.AddHours(1));
        var dir = Directory.CreateTempSubdirectory("hv-website-");
        var media = Directory.CreateDirectory(Path.Combine(dir.FullName, "covers")).FullName;
        var ring = Directory.CreateDirectory(Path.Combine(dir.FullName, "ring")).FullName;
        var pfx = Path.Combine(dir.FullName, "ephemeral.pfx");
        System.Diagnostics.Process? host = null, replica = null;
        try
        {
            await File.WriteAllBytesAsync(pfx, cert.Export(X509ContentType.Pfx, password));
            var port = FreePort();
            host = StartHost(port, pfx, password, ring, db, media);
            using var handler = new HttpClientHandler { ServerCertificateCustomValidationCallback = (_, c, _, _) => c?.GetCertHashString() == cert.GetCertHashString() };
            using var client = new HttpClient(handler) { BaseAddress = new Uri($"https://127.0.0.1:{port}/api/v1/") };
            await WaitReady(client, port, host);
            const string admin = "admin/website", pub = "public/website";
            var put = HttpMethod.Put; var post = HttpMethod.Post; var patch = HttpMethod.Patch;
            async Task<JsonElement> Get(string path) => await client.GetFromJsonAsync<JsonElement>(path);
            async Task<string> Token() => (await Get("auth/csrf")).GetProperty("requestToken").GetString()!;
            async Task<JsonElement> Send(HttpMethod method, string path, object body, string? token, int status)
            {
                using var msg = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
                if (token != null) msg.Headers.Add("X-CSRF-TOKEN", token);
                using var response = await client.SendAsync(msg);
                Assert.True((int)response.StatusCode == status, $"{method} {path}: expected {status}, got {(int)response.StatusCode}");
                return status is 200 or 201 ? await response.Content.ReadFromJsonAsync<JsonElement>() : default;
            }
            var initial = await Get(pub);
            Assert.True(initial.GetProperty("site").GetProperty("demo").GetBoolean());
            Assert.Equal(JsonValueKind.Null, initial.GetProperty("policy").ValueKind);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(admin)).StatusCode);
            var deniedService = new { name = "Servicio sintético", description = "Prueba de permisos", published = false };
            await Send(post, admin + "/services", deniedService, await Token(), 401);
            Assert.Equal(0L, await Scalar("SELECT count(*) FROM website.services"));
            var user = new { name = "Visitante", email = "visita@example.test", password };
            var csrf = await Token();
            await Send(post, "auth/register", user, csrf, 201);
            await Send(post, "auth/login", new { user.email, password }, csrf, 200);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(admin)).StatusCode);
            var general = new { name = "Demo", title = "Portada de prueba", description = "Alojamiento simulado", version = 1 };
            await Send(put, admin + "/general", general, await Token(), 403);
            await Send(post, admin + "/services", deniedService, null, 400);
            await Send(post, admin + "/services", deniedService, await Token(), 403);
            Assert.Equal(0L, await Scalar("SELECT count(*) FROM website.services"));
            await Send(post, "auth/logout", new { }, await Token(), 204);
            await Send(post, "auth/login", new { email = "admin@example.test", password }, await Token(), 200);
            csrf = await Token();
            await Send(put, admin + "/general", general, null, 400);
            await Send(put, admin + "/general", general, csrf, 200);
            await Send(put, admin + "/general", general, csrf, 409);
            Assert.Equal(general.title, (await Get(pub)).GetProperty("site").GetProperty("title").GetString());
            var service = await Send(post, admin + "/services", new { name = "Demo", description = "Privado", published = false }, csrf, 201);
            Assert.Empty((await Get(pub)).GetProperty("services").EnumerateArray());
            Assert.Single((await Get(admin)).GetProperty("services").EnumerateArray());
            var sid = service.GetProperty("id").GetGuid();
            await Send(patch, $"{admin}/services/{sid}", new { description = "Publicado", published = true, version = 1 }, csrf, 200);
            await Send(put, admin + "/contact", new { email = "demo@example.test", locationText = "javascript:alert(1)", version = 1 }, csrf, 400);
            await Send(put, admin + "/contact", new { email = "demo@example.test", locationText = "Lugar sintético", version = 1 }, csrf, 200);
            foreach(var action in new[]{"WEBSITE_GENERAL_UPDATE","WEBSITE_SERVICE_CREATE","WEBSITE_SERVICE_UPDATE","WEBSITE_CONTACT_UPDATE"})
                Assert.True((long)(await Scalar($"SELECT count(*) FROM reporting.audit_entries WHERE action='{action}' AND outcome='SUCCESS'"))!>0,$"Falta acción {action}");
            var current = await Get(pub);
            Assert.Equal("Publicado", current.GetProperty("services")[0].GetProperty("description").GetString());
            Assert.Equal("demo@example.test", current.GetProperty("contact").GetProperty("email").GetString());
            await Send(put, admin + "/policy-text", new { displayText = "Gracias por elegir nuestro hospedaje.", revision = 1 }, csrf, 503);
            await Scalar("INSERT INTO website.policies VALUES ('fixture',TIME '15:00',TIME '11:00',20,'BEFORE_CHECK_IN_TIME',true,clock_timestamp()); INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES ('fixture',1,'Anterior','Resumen histórico de fixture')");
            await Send(put, admin + "/policy-text", new { displayText = "Vigente", holdMinutes = 5, revision = 1 }, csrf, 400);
            const string complement = "Para más información, comuníquese con el hospedaje.";
            await Send(put, admin + "/policy-text", new { displayText = "La cancelación se admite en cualquier momento", revision = 1 }, csrf, 400);
            await Send(put, admin + "/policy-text", new { displayText = complement, revision = 1 }, csrf, 200);
            await Send(put, admin + "/policy-text", new { displayText = complement, revision = 1 }, csrf, 409);
            var policy = (await Get(pub)).GetProperty("policy");
            Assert.Equal(2L, policy.GetProperty("revision").GetInt64());
            Assert.Equal(20, policy.GetProperty("holdMinutes").GetInt32());
            await using (var content = new ContentDb(new DbContextOptionsBuilder<ContentDb>().UseNpgsql(db).Options))
            {
                IWebsiteFacade facade = new Hv.Website.Application.WebsiteFacade(new ContentStore(content), new CoverStore(media, ring), null!);
                var snapshot = await facade.CurrentPolicyAsync(default);
            Assert.Equal(("fixture", 2L, complement), (snapshot.Version, snapshot.Revision, snapshot.DisplayText));
            Assert.Contains("20 minutos", snapshot.OperationalText);
            }
            Assert.Equal("Anterior", await Scalar("SELECT display_text FROM website.policy_texts WHERE revision=1"));
            Assert.Equal("Resumen histórico de fixture", await Scalar("SELECT operational_text FROM website.policy_texts WHERE revision=1"));
            await Assert.ThrowsAsync<PostgresException>(() => Scalar("UPDATE website.policy_texts SET display_text='Cambio' WHERE revision=1"));
            await Assert.ThrowsAsync<PostgresException>(() => Scalar("UPDATE website.policies SET hold_minutes=4 WHERE version='fixture'"));
            Assert.Equal(22L, await Scalar("SELECT version FROM website.projection_versions WHERE name='website'"));
            Assert.Equal(3L, await Scalar("SELECT version FROM website.projection_versions WHERE name='services'"));
            Assert.Equal(7L, await Scalar("SELECT count(*) FROM website.outbox_events"));

            async Task<JsonElement> Cover(byte[] bytes, long version, int status)
            {
                using var form = new MultipartFormDataContent();
                form.Add(new ByteArrayContent(bytes), "file", "../../untrusted.jpg");
                form.Add(new StringContent(version.ToString()), "version");
                using var msg = new HttpRequestMessage(put, admin + "/cover") { Content = form };
                msg.Headers.Add("X-CSRF-TOKEN", csrf);
                using var response = await client.SendAsync(msg);
                Assert.True((int)response.StatusCode == status, $"cover: expected {status}, got {(int)response.StatusCode}");
                return status == 200 ? await response.Content.ReadFromJsonAsync<JsonElement>() : default;
            }
            await Cover("not an image"u8.ToArray(), 2, 415);
            await Cover(new byte[5 * 1024 * 1024 + 1], 2, 413);
            using var bitmap = new SKBitmap(4, 4); bitmap.Erase(SKColors.Red);
            using var image = SKImage.FromBitmap(bitmap);
            long version = 2;
            string? url = null;
            foreach (var format in new[] { SKEncodedImageFormat.Png, SKEncodedImageFormat.Jpeg, SKEncodedImageFormat.Webp })
            {
                using var data = image.Encode(format, 90);
                var view = await Cover(data.ToArray(), version++, 200);
                var newUrl = view.GetProperty("cover").GetProperty("url").GetString();
                Assert.NotEqual(url, newUrl); url = newUrl;
                Assert.Equal(version, view.GetProperty("version").GetInt64());
            }
            var second = FreePort(); replica = StartHost(second, pfx, password, ring, db, media);
            await WaitReady(client, second, replica);
            var published = await client.GetByteArrayAsync($"https://127.0.0.1:{second}{url}");
            async Task AssertPreviousCoverOnBothHosts()
            {
                foreach (var hostPort in new[] { port, second })
                {
                    var origin = $"https://127.0.0.1:{hostPort}";
                    var page = await Get(origin + "/api/v1/public/website");
                    var coverUrl = page.GetProperty("site").GetProperty("cover").GetProperty("url").GetString();
                    Assert.Equal(url, coverUrl);
                    Assert.Equal(published, await client.GetByteArrayAsync(origin + coverUrl));
                }
            }
            Assert.StartsWith("89504E470D0A1A0A", Convert.ToHexString(published));
            Assert.Equal(3, Directory.GetFiles(media).Length);
            var events = await Scalar("SELECT count(*) FROM website.outbox_events");
            var audit = await Scalar("SELECT count(*) FROM reporting.audit_entries");
            await Scalar("CREATE FUNCTION reporting.test_website_failure() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'synthetic failure'; END $$; CREATE TRIGGER test_failure BEFORE INSERT ON reporting.audit_entries FOR EACH ROW EXECUTE FUNCTION reporting.test_website_failure()");
            await Cover(published, version, 503);
            await AssertPreviousCoverOnBothHosts();
            await Scalar("DROP TRIGGER test_failure ON reporting.audit_entries");
            Directory.Move(media, media + "-offline");
            await Cover(published, version, 503);
            Directory.Move(media + "-offline", media);
            await AssertPreviousCoverOnBothHosts();
            var after = (await Get(pub)).GetProperty("site");
            Assert.Equal(url, after.GetProperty("cover").GetProperty("url").GetString());
            Assert.Equal(version, after.GetProperty("version").GetInt64());
            Assert.Equal(3L, await Scalar("SELECT count(*) FROM website.media"));
            Assert.Equal(events, await Scalar("SELECT count(*) FROM website.outbox_events"));
            Assert.Equal(audit, await Scalar("SELECT count(*) FROM reporting.audit_entries"));
            Assert.Equal(25L, await Scalar("SELECT version FROM website.projection_versions WHERE name='website'"));
        }
        finally { Stop(replica); Stop(host); dir.Delete(true); }
    }
}
