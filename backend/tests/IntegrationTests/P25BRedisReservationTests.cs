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
    private static string rootPathForP25B() { var p = new DirectoryInfo(AppContext.BaseDirectory); while (p is not null && !File.Exists(Path.Combine(p.FullName, "HospedajeVargas.sln"))) p = p.Parent; return p!.Parent!.FullName; }
    [Fact]
    public async Task P25B_ATX08_redis_stale_and_unavailable_never_authorizes_overlapping_reservations()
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
        var hostLog = new System.Collections.Concurrent.ConcurrentQueue<string>();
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
            start.Environment["Billing__AcademicDemoEnabled"] = "true";
            start.Environment["Identity__ThrottleKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
            start.Environment["Logging__LogLevel__Default"] = "Warning";
            start.RedirectStandardOutput = true; start.RedirectStandardError = true;
            host = Process.Start(start)!; host.OutputDataReceived += (_, e) => { if (e.Data is not null) hostLog.Enqueue(e.Data); }; host.ErrorDataReceived += (_, e) => { if (e.Data is not null) hostLog.Enqueue(e.Data); }; host.BeginOutputReadLine(); host.BeginErrorReadLine();
            using var handler = new HttpClientHandler { ServerCertificateCustomValidationCallback = (_, c, _, _) => c?.GetCertHashString() == cert.GetCertHashString() };
            using var client = new HttpClient(handler) { BaseAddress = new Uri($"https://127.0.0.1:{port}"), Timeout = TimeSpan.FromSeconds(10) };
            await WaitReady(client, port, host);
            await P25BReservationScenario(client, cert, adminPassword, sql, cacheDb, redis);
        }
        finally { Stop(host); await File.WriteAllLinesAsync(Path.Combine(rootPathForP25B(), "docs", "evidencias", "t25", "p25-b", $"at-x08-api-{Guid.NewGuid():N}.txt"), hostLog); dir.Delete(true); }
    }
}
