using System.Data;
using System.Text.Json;
using Hv.Website.Contracts;
using Npgsql;
using StackExchange.Redis;

namespace HospedajeVargas.Api.Caching;

// Solo procesa los DTO públicos de Website. La versión siempre procede de PostgreSQL.
public sealed class PublicWebsiteRedis(IConfiguration configuration, IHostEnvironment environment) : IAsyncDisposable
{
    private readonly string? connectionString = configuration.GetConnectionString("Redis");
    private readonly SemaphoreSlim gate = new(1, 1);
    private Task<ConnectionMultiplexer>? connectionTask;
    public bool Enabled => !string.IsNullOrWhiteSpace(connectionString);
    public string EnvironmentName { get; } = Sanitize(environment.EnvironmentName);
    private static string Sanitize(string name) => new(name.ToLowerInvariant().Select(c => char.IsAsciiLetterOrDigit(c) || c == '-' ? c : '-').ToArray());
    public async Task<IDatabase?> DatabaseAsync(CancellationToken ct)
    {
        if (!Enabled) return null;
        Task<ConnectionMultiplexer> pending;
        await gate.WaitAsync(ct);
        try
        {
            if (connectionTask is null || connectionTask.IsFaulted || connectionTask.IsCanceled)
            {
                var options = ConfigurationOptions.Parse(connectionString!);
                options.AbortOnConnectFail = false;
                options.ConnectTimeout = 200;
                options.AsyncTimeout = 200;
                options.SyncTimeout = 200;
                options.ConnectRetry = 1;
                connectionTask = ConnectionMultiplexer.ConnectAsync(options);
            }
            pending = connectionTask;
        }
        finally { gate.Release(); }
        return (await pending.WaitAsync(TimeSpan.FromMilliseconds(300), ct)).GetDatabase();
    }
    public async ValueTask DisposeAsync()
    {
        if (connectionTask is not null)
        {
            try { (await connectionTask).Dispose(); } catch (RedisException) { }
        }
        gate.Dispose();
    }
}

public sealed class PublicWebsiteReader(IWebsiteFacade website, NpgsqlConnection postgres, PublicWebsiteRedis redis,
    ILogger<PublicWebsiteReader> logger) : IPublicWebsiteReader
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(250);
    private sealed record PublicContent(SiteView Site, ContactView Contact, PolicyView? Policy);
    private sealed record Versions(long Website, long Services);

    public async Task<WebsiteView> ReadAsync(CancellationToken ct)
    {
        if (!redis.Enabled) return await website.ReadAsync(true, ct);
        var current = await ReadVersionsAsync(ct); // Sin PostgreSQL no se sirve caché antigua.
        var (contentKey, servicesKey) = Keys(current);
        try
        {
            var db = await redis.DatabaseAsync(ct);
            if (db is not null)
            {
                var values = await db.StringGetAsync([contentKey, servicesKey]).WaitAsync(Timeout, ct);
                if (values[0].HasValue && values[1].HasValue)
                {
                    var content = JsonSerializer.Deserialize<PublicContent>((string)values[0]!, Json);
                    var services = JsonSerializer.Deserialize<ServiceView[]>((string)values[1]!, Json);
                    if (content?.Site is not null && content.Contact is not null && services is not null && services.All(service => service.Published))
                        return new(content.Site, services, content.Contact, content.Policy);
                }
            }
        }
        catch (JsonException) { logger.LogWarning("Proyección pública Redis inválida; se consultará PostgreSQL."); }
        catch (Exception e) when (e is RedisException or TimeoutException or ArgumentException)
        {
            logger.LogWarning("Redis público no disponible; se consultará PostgreSQL.");
            // No esperar un segundo timeout de escritura cuando Redis está caído.
            return await website.ReadAsync(true, ct);
        }

        // ReadAsync usa un snapshot REPEATABLE READ; dos lecturas de versión
        // monotónica impiden publicar con una clave incorrecta ante commits concurrentes.
        var result = await website.ReadAsync(true, ct);
        var after = await ReadVersionsAsync(ct);
        if (after != current) return result;
        try
        {
            var db = await redis.DatabaseAsync(ct);
            if (db is not null)
            {
                var content = JsonSerializer.Serialize(new PublicContent(result.Site, result.Contact, result.Policy), Json);
                var services = JsonSerializer.Serialize(result.Services, Json);
                await Task.WhenAll(db.StringSetAsync(contentKey, content, TimeSpan.FromSeconds(600)),
                    db.StringSetAsync(servicesKey, services, TimeSpan.FromSeconds(900))).WaitAsync(Timeout, ct);
            }
        }
        catch (Exception e) when (e is RedisException or TimeoutException or JsonException or ArgumentException)
        { logger.LogWarning("No se pudo actualizar la caché pública Redis; se conserva la respuesta de PostgreSQL."); }
        return result;
    }

    private (RedisKey Content, RedisKey Services) Keys(Versions v) =>
        ($"hv:{redis.EnvironmentName}:website:{v.Website}", $"hv:{redis.EnvironmentName}:services:{v.Services}");

    private async Task<Versions> ReadVersionsAsync(CancellationToken ct)
    {
        if (postgres.State != ConnectionState.Open) await postgres.OpenAsync(ct);
        await using var command = new NpgsqlCommand("SELECT name,version FROM website.projection_versions WHERE name IN ('website','services')", postgres);
        await using var reader = await command.ExecuteReaderAsync(ct);
        long? websiteVersion = null, servicesVersion = null;
        while (await reader.ReadAsync(ct))
        {
            if (reader.GetString(0) == "website") websiteVersion = reader.GetInt64(1);
            else if (reader.GetString(0) == "services") servicesVersion = reader.GetInt64(1);
        }
        return new(websiteVersion ?? throw new InvalidOperationException("Falta versión pública website."),
            servicesVersion ?? throw new InvalidOperationException("Falta versión pública services."));
    }
}
