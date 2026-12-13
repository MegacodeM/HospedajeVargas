using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Npgsql;
using StackExchange.Redis;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;
using Xunit;

namespace Hv.IntegrationTests;

public sealed partial class HttpsCsrfTests
{
    [Fact]
    public async Task T25_public_website_uses_versioned_redis_and_falls_back_to_postgres()
    {
        var redisPort = FreePort();
        await using var pg = new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c => { foreach (var b in c.HostConfig.PortBindings.Values) foreach (var p in b) p.HostIP = "127.0.0.1"; }).Build();
        await using var redis = new RedisBuilder().WithImage("redis:8.2.3")
            .WithCreateParameterModifier(c => { foreach (var b in c.HostConfig.PortBindings.Values) foreach (var p in b) { p.HostIP = "127.0.0.1"; p.HostPort = redisPort.ToString(System.Globalization.CultureInfo.InvariantCulture); } }).Build();
        await pg.StartAsync(); await redis.StartAsync();
        var ownerDatabase = pg.GetConnectionString();
        await using var sql = new NpgsqlConnection(ownerDatabase); await sql.OpenAsync();
        var migratorPassword = Guid.NewGuid().ToString("N"); var runtimePassword = Guid.NewGuid().ToString("N");
        await using (var provision = new NpgsqlCommand($"""
            CREATE ROLE hv_migrator LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE PASSWORD '{migratorPassword}';
            CREATE ROLE hv_runtime LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE PASSWORD '{runtimePassword}';
            GRANT CREATE ON DATABASE postgres TO hv_migrator; CREATE EXTENSION IF NOT EXISTS btree_gist;
            CREATE SCHEMA identity AUTHORIZATION hv_migrator; CREATE SCHEMA rooms AUTHORIZATION hv_migrator;
            CREATE SCHEMA reservations AUTHORIZATION hv_migrator; CREATE SCHEMA billing AUTHORIZATION hv_migrator;
            CREATE SCHEMA notifications AUTHORIZATION hv_migrator; CREATE SCHEMA reporting AUTHORIZATION hv_migrator;
            CREATE SCHEMA website AUTHORIZATION hv_migrator;
            GRANT USAGE ON SCHEMA identity, rooms, reservations, billing, notifications, reporting, website TO hv_runtime;
            """, sql)) await provision.ExecuteNonQueryAsync();
        var migrator = new NpgsqlConnectionStringBuilder(ownerDatabase) { Username = "hv_migrator", Password = migratorPassword }.ConnectionString;
        var database = new NpgsqlConnectionStringBuilder(ownerDatabase) { Username = "hv_runtime", Password = runtimePassword }.ConnectionString;
        await IdentityMigrationTests.MigrateWithHostAsync(migrator);
        var adminPassword = $"Hv-{Guid.NewGuid():N}Aa9!";
        await InitialAdministratorTests.RunBootstrap(database, adminPassword);
        var testRedisOptions = ConfigurationOptions.Parse(redis.GetConnectionString());
        testRedisOptions.AllowAdmin = true; // Solo para INFO en el contenedor efímero.
        using var cache = await ConnectionMultiplexer.ConnectAsync(testRedisOptions);
        var cacheDb = cache.GetDatabase();
        var redisServer = cache.GetServer(cache.GetEndPoints().Single());
        async Task<long> Counter(string name)
        {
            var info = await redisServer.InfoAsync("stats");
            return long.Parse(info.SelectMany(group => group).Single(item => item.Key == name).Value, System.Globalization.CultureInfo.InvariantCulture);
        }
        using var rsa = RSA.Create(2048);
        var csr = new CertificateRequest("CN=localhost", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var san = new SubjectAlternativeNameBuilder(); san.AddIpAddress(IPAddress.Loopback); csr.CertificateExtensions.Add(san.Build());
        using var cert = csr.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2), DateTimeOffset.UtcNow.AddHours(1));
        var dir = Directory.CreateTempSubdirectory("hv-t25-");
        var ring = Directory.CreateDirectory(Path.Combine(dir.FullName, "keys"));
        var media = Directory.CreateDirectory(Path.Combine(dir.FullName, "media"));
        var password = Guid.NewGuid().ToString("N");
        var pfx = Path.Combine(dir.FullName, "temporary.pfx");
        await File.WriteAllBytesAsync(pfx, cert.Export(X509ContentType.Pfx, password));
        Process? host = null;
        try
        {
            var root = new DirectoryInfo(AppContext.BaseDirectory);
            while (root is not null && !File.Exists(Path.Combine(root.FullName, "HospedajeVargas.sln"))) root = root.Parent;
            Assert.NotNull(root);
            var port = FreePort();
            var start = new ProcessStartInfo("dotnet") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = root.FullName };
            start.ArgumentList.Add(Path.Combine(root.FullName, "src", "HospedajeVargas.Api", "bin", "Debug", "net10.0", "HospedajeVargas.Api.dll"));
            start.Environment["ASPNETCORE_ENVIRONMENT"] = "Testing";
            start.Environment["ASPNETCORE_URLS"] = $"https://127.0.0.1:{port}";
            start.Environment["Kestrel__Certificates__Default__Path"] = pfx;
            start.Environment["Kestrel__Certificates__Default__Password"] = password;
            start.Environment["DataProtection__KeyDirectory"] = ring.FullName;
            start.Environment["DataProtection__CertificatePath"] = pfx;
            start.Environment["DataProtection__CertificatePassword"] = password;
            start.Environment["Website__MediaDirectory"] = media.FullName;
            start.Environment["ConnectionStrings__Database"] = database;
            start.Environment["ConnectionStrings__Redis"] = redis.GetConnectionString();
            start.Environment["Identity__ThrottleKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
            start.Environment["Logging__LogLevel__Default"] = "Warning";
            host = Process.Start(start)!;
            using var handler = new HttpClientHandler { ServerCertificateCustomValidationCallback = (_, c, _, _) => c?.GetCertHashString() == cert.GetCertHashString() };
            using var client = new HttpClient(handler) { BaseAddress = new Uri($"https://127.0.0.1:{port}"), Timeout = TimeSpan.FromSeconds(10) };
            await WaitReady(client, port, host);
            var websiteKey = "hv:testing:website:1"; var servicesKey = "hv:testing:services:1";
            Assert.False(await cacheDb.KeyExistsAsync(websiteKey)); Assert.False(await cacheDb.KeyExistsAsync(servicesKey));
            var missesBefore = await Counter("keyspace_misses");
            var first = await client.GetFromJsonAsync<JsonElement>("/api/v1/public/website");
            Assert.True(await Counter("keyspace_misses") >= missesBefore + 2);
            Assert.True(await cacheDb.KeyExistsAsync(websiteKey)); Assert.True(await cacheDb.KeyExistsAsync(servicesKey));
            var websiteTtl = await cacheDb.KeyTimeToLiveAsync(websiteKey); var servicesTtl = await cacheDb.KeyTimeToLiveAsync(servicesKey);
            Assert.InRange(websiteTtl!.Value.TotalSeconds, 580, 600); Assert.InRange(servicesTtl!.Value.TotalSeconds, 880, 900);
            var cached = (string)(await cacheDb.StringGetAsync(websiteKey))!;
            Assert.DoesNotContain("password", cached, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("session", cached, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("guest", cached, StringComparison.OrdinalIgnoreCase);
            var hitsBefore = await Counter("keyspace_hits");
            var second = await client.GetFromJsonAsync<JsonElement>("/api/v1/public/website");
            Assert.True(await Counter("keyspace_hits") >= hitsBefore + 2);
            Assert.Equal(first.GetProperty("site").GetProperty("title").GetString(), second.GetProperty("site").GetProperty("title").GetString());
            await cacheDb.KeyExpireAsync(websiteKey, TimeSpan.FromSeconds(1));
            await cacheDb.KeyExpireAsync(servicesKey, TimeSpan.FromSeconds(1));
            await Task.Delay(1300);
            Assert.False(await cacheDb.KeyExistsAsync(websiteKey)); Assert.False(await cacheDb.KeyExistsAsync(servicesKey));
            await client.GetFromJsonAsync<JsonElement>("/api/v1/public/website");
            Assert.True(await cacheDb.KeyExistsAsync(websiteKey)); Assert.True(await cacheDb.KeyExistsAsync(servicesKey));
            async Task<string> Csrf() => (await client.GetFromJsonAsync<JsonElement>("/api/v1/auth/csrf")).GetProperty("requestToken").GetString()!;
            using (var login = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login") { Content = JsonContent.Create(new { email = "admin@example.test", password = adminPassword }) })
            {
                login.Headers.Add("X-CSRF-TOKEN", await Csrf());
                using var response = await client.SendAsync(login); Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            }
            await P25Catalog(client, cacheDb, sql, ownerDatabase, Counter, Csrf);
            var currentSite = first.GetProperty("site");
            using (var update = new HttpRequestMessage(HttpMethod.Put, "/api/v1/admin/website/general") { Content = JsonContent.Create(new {
                name = currentSite.GetProperty("name").GetString(), title = "Portada sintética nueva",
                description = currentSite.GetProperty("description").GetString(), version = currentSite.GetProperty("version").GetInt64() }) })
            {
                update.Headers.Add("X-CSRF-TOKEN", await Csrf());
                using var response = await client.SendAsync(update); Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            }
            for (var attempt = 0; attempt < 60 && await cacheDb.KeyExistsAsync(websiteKey); attempt++) await Task.Delay(200);
            Assert.False(await cacheDb.KeyExistsAsync(websiteKey)); // Outbox solo puede procesarse tras el commit.
            var changed = await client.GetFromJsonAsync<JsonElement>("/api/v1/public/website");
            Assert.Equal("Portada sintética nueva", changed.GetProperty("site").GetProperty("title").GetString());
            Assert.True(await cacheDb.KeyExistsAsync("hv:testing:website:2"));
            await cacheDb.StringSetAsync(websiteKey, cached, TimeSpan.FromSeconds(600)); // Escritura tardía de versión anterior.
            var afterLateWrite = await client.GetFromJsonAsync<JsonElement>("/api/v1/public/website");
            Assert.Equal("Portada sintética nueva", afterLateWrite.GetProperty("site").GetProperty("title").GetString());
            using (var service = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/website/services") { Content = JsonContent.Create(new {
                name = "Servicio sintético", description = "Servicio de prueba", published = true }) })
            {
                service.Headers.Add("X-CSRF-TOKEN", await Csrf());
                using var response = await client.SendAsync(service); Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            }
            for (var attempt = 0; attempt < 60 && (await cacheDb.KeyExistsAsync("hv:testing:website:2") || await cacheDb.KeyExistsAsync(servicesKey)); attempt++) await Task.Delay(200);
            Assert.False(await cacheDb.KeyExistsAsync("hv:testing:website:2"));
            Assert.False(await cacheDb.KeyExistsAsync(servicesKey));
            var afterService = await client.GetFromJsonAsync<JsonElement>("/api/v1/public/website");
            Assert.Contains(afterService.GetProperty("services").EnumerateArray(), item => item.GetProperty("name").GetString() == "Servicio sintético");
            Assert.True(await cacheDb.KeyExistsAsync("hv:testing:website:3"));
            Assert.True(await cacheDb.KeyExistsAsync("hv:testing:services:2"));
            var eventCount = (long)(await new NpgsqlCommand("SELECT count(*) FROM website.outbox_events", sql).ExecuteScalarAsync())!;
            await using (var inject = new NpgsqlCommand("CREATE FUNCTION reporting.t25_reject_audit() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'synthetic rollback'; END $$; CREATE TRIGGER t25_reject_audit BEFORE INSERT ON reporting.audit_entries FOR EACH ROW EXECUTE FUNCTION reporting.t25_reject_audit()", sql))
                await inject.ExecuteNonQueryAsync();
            var currentSiteAfterService = afterService.GetProperty("site");
            using (var update = new HttpRequestMessage(HttpMethod.Put, "/api/v1/admin/website/general") { Content = JsonContent.Create(new {
                name = currentSiteAfterService.GetProperty("name").GetString(), title = "No confirmar",
                description = currentSiteAfterService.GetProperty("description").GetString(), version = currentSiteAfterService.GetProperty("version").GetInt64() }) })
            {
                update.Headers.Add("X-CSRF-TOKEN", await Csrf());
                using var response = await client.SendAsync(update); Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            }
            Assert.Equal(eventCount, (long)(await new NpgsqlCommand("SELECT count(*) FROM website.outbox_events", sql).ExecuteScalarAsync())!);
            await Task.Delay(TimeSpan.FromSeconds(3)); // Un relay exitoso habría tenido oportunidad de invalidar.
            Assert.True(await cacheDb.KeyExistsAsync("hv:testing:website:3"));
            Assert.True(await cacheDb.KeyExistsAsync("hv:testing:services:2"));
            await using (var tx = await sql.BeginTransactionAsync())
            {
                await using var change = new NpgsqlCommand("UPDATE website.site_settings SET title='No confirmar'; UPDATE website.projection_versions SET version=version+1 WHERE name='website'", sql, tx);
                await change.ExecuteNonQueryAsync(); await tx.RollbackAsync();
            }
            var afterRollback = await client.GetFromJsonAsync<JsonElement>("/api/v1/public/website");
            Assert.Equal("Portada sintética nueva", afterRollback.GetProperty("site").GetProperty("title").GetString());
            Assert.False(await cacheDb.KeyExistsAsync("hv:testing:website:4"));
            Assert.True(await cacheDb.KeyExistsAsync("hv:testing:website:3"));
            await redis.StopAsync();
            using (var catalogFallback = await client.GetAsync("/api/v1/public/rooms")) Assert.Equal(HttpStatusCode.OK, catalogFallback.StatusCode);
            var fallbackWatch = Stopwatch.StartNew();
            var fallback = await client.GetFromJsonAsync<JsonElement>("/api/v1/public/website");
            Assert.True(fallbackWatch.Elapsed < TimeSpan.FromSeconds(2), "El fallback excedió dos segundos en el entorno de prueba.");
            Assert.Equal("Portada sintética nueva", fallback.GetProperty("site").GetProperty("title").GetString());
            await redis.StartAsync();
            bool recovered = false;
            var recoveryDeadline = DateTimeOffset.UtcNow.AddSeconds(20);
            while (DateTimeOffset.UtcNow < recoveryDeadline && !recovered)
            {
                try
                {
                    var current = await client.GetFromJsonAsync<JsonElement>("/api/v1/public/website");
                    recovered = current.GetProperty("site").GetProperty("title").GetString() == "Portada sintética nueva" && await cacheDb.KeyExistsAsync("hv:testing:website:3").WaitAsync(TimeSpan.FromSeconds(1));
                }
                catch (Exception e) when (e is RedisException or TimeoutException) { }
                if (!recovered) await Task.Delay(200);
            }
            Assert.True(recovered, "Redis no se recuperó y repobló la proyección vigente.");
            await client.GetFromJsonAsync<JsonElement>("/api/v1/public/rooms");
            await using (var versions = new NpgsqlCommand("SELECT (SELECT version FROM rooms.projection_versions WHERE name='catalog'), (SELECT version FROM billing.projection_versions WHERE name='catalog')", sql))
            await using (var versionReader = await versions.ExecuteReaderAsync())
            {
                Assert.True(await versionReader.ReadAsync());
                var hash = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("list:1:20::"))).ToLowerInvariant();
                Assert.True(await cacheDb.KeyExistsAsync($"hv:testing:catalog:{versionReader.GetInt64(0)}:{versionReader.GetInt64(1)}:{hash}"));
            }
            if (Environment.GetEnvironmentVariable("P25_MEASURE") == "1")
            {
                using var benchHandler = new HttpClientHandler { ServerCertificateCustomValidationCallback = (_, c, _, _) => c?.GetCertHashString() == cert.GetCertHashString() };
                using var bench = new HttpClient(benchHandler) { BaseAddress = client.BaseAddress, Timeout = TimeSpan.FromSeconds(10) };
                var rounds = new List<object>();
                static double P(double[] a, double q) => a.Order().ElementAt((int)Math.Ceiling(a.Length * q) - 1);
                foreach (var enabled in new[] { true, false, false, true, true, false })
                {
                    Stop(host); host = null;
                    if (enabled) start.Environment["ConnectionStrings__Redis"] = redis.GetConnectionString();
                    else start.Environment.Remove("ConnectionStrings__Redis");
                    host = Process.Start(start)!; await WaitReady(bench, port, host);
                    for (var i = 0; i < 5; i++) { using var warm = await bench.GetAsync("/api/v1/public/rooms"); warm.EnsureSuccessStatusCode(); await warm.Content.ReadAsByteArrayAsync(); }
                    var beforeHits = await Counter("keyspace_hits"); var beforeMisses = await Counter("keyspace_misses");
                    var samples = new double[50];
                    for (var i = 0; i < samples.Length; i++)
                    {
                        var watch = Stopwatch.StartNew(); using var response = await bench.GetAsync("/api/v1/public/rooms");
                        response.EnsureSuccessStatusCode(); await response.Content.ReadAsByteArrayAsync(); samples[i] = watch.Elapsed.TotalMilliseconds;
                    }
                    rounds.Add(new { redis = enabled, solicitudes = samples.Length, p50Ms = P(samples, .50), p95Ms = P(samples, .95), hits = await Counter("keyspace_hits") - beforeHits, misses = await Counter("keyspace_misses") - beforeMisses, samplesMs = samples });
                }
                var evidence = Path.Combine(root.Parent!.FullName, "docs", "evidencias", "t25", "p25-a", $"latencias-{Guid.NewGuid():N}.json");
                await File.WriteAllTextAsync(evidence, JsonSerializer.Serialize(new { metodo = "HTTPS local, misma BD sintética y hardware, 6 rondas alternadas, 5 calentamientos y 50 solicitudes secuenciales por ronda; un solo host", rounds }, new JsonSerializerOptions { WriteIndented = true }));
            }
            if (Environment.GetEnvironmentVariable("T25_MEASURE") == "1")
            {
                using var benchmarkHandler = new HttpClientHandler { ServerCertificateCustomValidationCallback = (_, c, _, _) => c?.GetCertHashString() == cert.GetCertHashString() };
                using var benchmark = new HttpClient(benchmarkHandler) { BaseAddress = client.BaseAddress, Timeout = TimeSpan.FromSeconds(10) };
                async Task<double[]> Measure()
                {
                    for (var i = 0; i < 3; i++) using (var warmup = await benchmark.GetAsync("/api/v1/public/website")) warmup.EnsureSuccessStatusCode();
                    var samples = new double[20];
                    for (var i = 0; i < samples.Length; i++)
                    {
                        var watch = Stopwatch.StartNew();
                        using var response = await benchmark.GetAsync("/api/v1/public/website");
                        response.EnsureSuccessStatusCode(); await response.Content.ReadAsByteArrayAsync();
                        samples[i] = watch.Elapsed.TotalMilliseconds;
                    }
                    return samples;
                }
                var startHits = await Counter("keyspace_hits"); var startMisses = await Counter("keyspace_misses");
                var on = await Measure();
                var hits = await Counter("keyspace_hits") - startHits; var misses = await Counter("keyspace_misses") - startMisses;
                Stop(host); host = null;
                start.Environment.Remove("ConnectionStrings__Redis");
                host = Process.Start(start)!; await WaitReady(benchmark, port, host);
                var off = await Measure();
                static double Percentile(double[] values, double percentile) => values.Order().ElementAt((int)Math.Ceiling(values.Length * percentile) - 1);
                var result = new { metodo = "HTTPS local secuencial; misma base sintética; 3 calentamientos y 20 muestras por configuración; sin carga concurrente",
                    cache = new { p50Ms = Percentile(on, .50), p95Ms = Percentile(on, .95), muestrasMs = on, hits, misses, hitRate = hits + misses == 0 ? (double?)null : (double)hits / (hits + misses) },
                    sinCache = new { p50Ms = Percentile(off, .50), p95Ms = Percentile(off, .95), muestrasMs = off } };
                var evidence = Path.Combine(root.Parent!.FullName, "docs", "evidencias", "t25");
                Directory.CreateDirectory(evidence);
                var output = Path.Combine(evidence, $"website-latencias-{Guid.NewGuid():N}.json");
                await File.WriteAllTextAsync(output, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            }
        }
        finally { Stop(host); dir.Delete(true); }
    }
}
