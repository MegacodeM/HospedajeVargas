using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Hv.Rooms.Contracts;
using Npgsql;
using StackExchange.Redis;

namespace HospedajeVargas.Api.Caching;

public sealed class PublicCatalogReader(IRoomCatalogFacade source, NpgsqlConnection postgres, PublicWebsiteRedis redis,
    ILogger<PublicCatalogReader> logger) : IPublicCatalogReader
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(250);
    private sealed record Versions(long Rooms, long Billing);

    public Task<InventoryPage<PublicRoom>> ListAsync(CatalogFilter filter, CancellationToken ct)
    {
        if (filter.Page < 1 || filter.PageSize is < 1 or > 50 || filter.TypeId == Guid.Empty || filter.Guests is < 1 or > 100)
            throw new InventoryException(400);
        return ReadAsync($"list:{filter.Page}:{filter.PageSize}:{filter.TypeId:D}:{filter.Guests}", () => source.ListAsync(filter, ct), ct);
    }
    public Task<PublicRoom> DetailAsync(Guid id, CancellationToken ct)
    {
        if (id == Guid.Empty) throw new InventoryException(400);
        return ReadAsync($"detail:{id:D}", () => source.DetailAsync(id, ct), ct);
    }
    private async Task<T> ReadAsync<T>(string filter, Func<Task<T>> read, CancellationToken ct) where T : class
    {
        if (!redis.Enabled) return await read();
        var current = await VersionsAsync(ct);
        var prefix = $"hv:{redis.EnvironmentName}:catalog";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(filter))).ToLowerInvariant();
        var key = $"{prefix}:{current.Rooms}:{current.Billing}:{hash}";
        try
        {
            var db = await redis.DatabaseAsync(ct);
            if (db is not null)
            {
                var value = await db.StringGetAsync(key).WaitAsync(Timeout, ct);
                if (value.HasValue && JsonSerializer.Deserialize<T>((string)value!, Json) is { } hit) return hit;
            }
        }
        catch (JsonException) { logger.LogWarning("Catálogo Redis inválido; se consultará PostgreSQL."); }
        catch (Exception e) when (e is RedisException or TimeoutException or ArgumentException)
        { logger.LogWarning("Redis de catálogo no disponible; se consultará PostgreSQL."); return await read(); }
        var result = await read(); // CatalogService usa snapshot de lectura REPEATABLE READ.
        if (await VersionsAsync(ct) != current) return result;
        try
        {
            var db = await redis.DatabaseAsync(ct);
            if (db is not null)
            {
                const string script = "redis.call('SET',KEYS[1],ARGV[1],'EX',300); for i=2,3 do redis.call('SADD',KEYS[i],KEYS[1]); redis.call('EXPIRE',KEYS[i],300); end; return 1";
                await db.ScriptEvaluateAsync(script,
                    [key, $"{prefix}:rooms-index:{current.Rooms}", $"{prefix}:billing-index:{current.Billing}"],
                    [JsonSerializer.Serialize(result, Json)]).WaitAsync(Timeout, ct);
            }
        }
        catch (Exception e) when (e is RedisException or TimeoutException or JsonException or ArgumentException)
        { logger.LogWarning("No se pudo actualizar la caché de catálogo."); }
        return result;
    }
    private async Task<Versions> VersionsAsync(CancellationToken ct)
    {
        if (postgres.State != ConnectionState.Open) await postgres.OpenAsync(ct);
        await using var command = new NpgsqlCommand("SELECT (SELECT version FROM rooms.projection_versions WHERE name='catalog'), (SELECT version FROM billing.projection_versions WHERE name='catalog')", postgres);
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct) || reader.IsDBNull(0) || reader.IsDBNull(1)) throw new InvalidOperationException("Faltan versiones del catálogo.");
        return new(reader.GetInt64(0), reader.GetInt64(1));
    }
}
