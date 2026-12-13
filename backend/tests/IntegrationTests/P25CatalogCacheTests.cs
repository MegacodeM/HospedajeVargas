using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Npgsql;
using StackExchange.Redis;
using Xunit;

namespace Hv.IntegrationTests;
public sealed partial class HttpsCsrfTests
{
    private static async Task P25Catalog(HttpClient client, IDatabase cache, NpgsqlConnection sql, string ownerDatabase, Func<string, Task<long>> counter, Func<Task<string>> csrf)
    {
        string Key(long rooms, long billing) => $"hv:testing:catalog:{rooms}:{billing}:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("list:1:20::"))).ToLowerInvariant();
        async Task<long> Version(string schema) => (long)(await new NpgsqlCommand($"SELECT version FROM {schema}.projection_versions WHERE name='catalog'", sql).ExecuteScalarAsync())!;
        async Task<JsonElement> Get() => await client.GetFromJsonAsync<JsonElement>("/api/v1/public/rooms");
        async Task<JsonElement> Send(HttpMethod method, string path, object body, HttpStatusCode expected)
        {
            using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
            request.Headers.Add("X-CSRF-TOKEN", await csrf());
            using var response = await client.SendAsync(request);
            Assert.Equal(expected, response.StatusCode);
            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }
        async Task Deleted(string key)
        {
            for (var i = 0; i < 60 && await cache.KeyExistsAsync(key); i++) await Task.Delay(200);
            Assert.False(await cache.KeyExistsAsync(key));
        }
        var roomVersion = await Version("rooms"); var billingVersion = await Version("billing");
        var firstKey = Key(roomVersion, billingVersion);
        Assert.False(await cache.KeyExistsAsync(firstKey));
        var miss = await counter("keyspace_misses");
        var first = await Get();
        Assert.True(await counter("keyspace_misses") > miss);
        Assert.True(await cache.KeyExistsAsync(firstKey));
        Assert.InRange((await cache.KeyTimeToLiveAsync(firstKey))!.Value.TotalSeconds, 280, 300);
        var hits = await counter("keyspace_hits");
        Assert.Equal(first.GetRawText(), (await Get()).GetRawText());
        Assert.True(await counter("keyspace_hits") > hits);
        await cache.KeyExpireAsync(firstKey, TimeSpan.FromSeconds(1)); // Solo la clave efímera de prueba.
        await Task.Delay(1300);
        Assert.False(await cache.KeyExistsAsync(firstKey));
        await Get(); Assert.True(await cache.KeyExistsAsync(firstKey));
        var type = await Send(HttpMethod.Post, "/api/v1/admin/room-types", new { name = "Tipo P25 sintético", description = "Prueba", capacity = 2 }, HttpStatusCode.Created);
        Assert.True(await Version("rooms") > roomVersion);
        await Deleted(firstKey);
        roomVersion = await Version("rooms");
        await Get(); var secondKey = Key(roomVersion, billingVersion); Assert.True(await cache.KeyExistsAsync(secondKey));
        await Send(HttpMethod.Put, $"/api/v1/admin/room-types/{type.GetProperty("id").GetGuid():D}/base-rate", new { amount = "100.00", expectedVersion = 0 }, HttpStatusCode.OK);
        Assert.True(await Version("billing") > billingVersion);
        await Deleted(secondKey);
        billingVersion = await Version("billing");
        await Get(); Assert.True(await cache.KeyExistsAsync(Key(roomVersion, billingVersion)));
        var room = await Send(HttpMethod.Post, "/api/v1/admin/rooms", new { number = "P251", typeId = type.GetProperty("id").GetGuid(), capacity = 2, initialCleaning = "LIMPIA", inspectionConfirmed = true }, HttpStatusCode.Created);
        var roomId = room.GetProperty("id").GetGuid();
        using var bitmap = new SkiaSharp.SKBitmap(4, 4); bitmap.Erase(SkiaSharp.SKColors.Blue);
        using var image = SkiaSharp.SKImage.FromBitmap(bitmap); using var png = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 90);
        async Task Photo(long version)
        {
            using var form = new MultipartFormDataContent(); form.Add(new ByteArrayContent(png.ToArray()), "file", "synthetic.png"); form.Add(new StringContent(version.ToString()), "version");
            using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/rooms/{roomId:D}/photo") { Content = form }; request.Headers.Add("X-CSRF-TOKEN", await csrf());
            using var response = await client.SendAsync(request); Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        await Photo(1);
        await Send(HttpMethod.Put, $"/api/v1/admin/rooms/{roomId:D}/publication", new { published = true, version = 2 }, HttpStatusCode.OK);
        roomVersion = await Version("rooms"); var beforePhotoKey = Key(roomVersion, billingVersion);
        var published = await Get(); Assert.Single(published.GetProperty("items").EnumerateArray());
        var oldPhoto = published.GetProperty("items")[0].GetProperty("photo").GetProperty("id").GetGuid();
        Assert.True(await cache.KeyExistsAsync(beforePhotoKey));
        await Photo(3); await Deleted(beforePhotoKey);
        var photographed = await Get(); Assert.NotEqual(oldPhoto, photographed.GetProperty("items")[0].GetProperty("photo").GetProperty("id").GetGuid());
        // Una lectura real queda detenida en PostgreSQL mientras se confirma una tarifa nueva.
        await using (var blocker = new NpgsqlConnection(ownerDatabase))
        {
            await blocker.OpenAsync(); await using var transaction = await blocker.BeginTransactionAsync();
            await using (var lockTable = new NpgsqlCommand("LOCK TABLE rooms.rooms IN ACCESS EXCLUSIVE MODE", blocker, transaction)) await lockTable.ExecuteNonQueryAsync();
            var pending = client.GetFromJsonAsync<JsonElement>("/api/v1/public/rooms?pageSize=19");
            var waiting = false;
            for (var i = 0; i < 80 && !waiting; i++)
            {
                await using var probe = new NpgsqlCommand("SELECT EXISTS(SELECT FROM pg_stat_activity WHERE wait_event_type='Lock' AND query ILIKE '%rooms.rooms%' AND pid <> pg_backend_pid())", sql);
                waiting = (bool)(await probe.ExecuteScalarAsync())!;
                if (!waiting) await Task.Delay(50);
            }
            Assert.True(waiting, "La lectura no llegó a esperar el bloqueo de prueba.");
            await Send(HttpMethod.Put, $"/api/v1/admin/room-types/{type.GetProperty("id").GetGuid():D}/base-rate", new { amount = "120.00", expectedVersion = 1 }, HttpStatusCode.OK);
            await transaction.CommitAsync();
            var oldSnapshot = await pending;
            Assert.Equal("100.00", oldSnapshot.GetProperty("items")[0].GetProperty("indicativeNightPrice").GetString());
            var current = await client.GetFromJsonAsync<JsonElement>("/api/v1/public/rooms?pageSize=19");
            Assert.Equal("120.00", current.GetProperty("items")[0].GetProperty("indicativeNightPrice").GetString());
            billingVersion = await Version("billing");
        }
        roomVersion = await Version("rooms"); var beforeUnpublish = Key(roomVersion, billingVersion);
        await Get(); Assert.True(await cache.KeyExistsAsync(beforeUnpublish));
        var eventCount = (long)(await new NpgsqlCommand("SELECT count(*) FROM rooms.outbox_events", sql).ExecuteScalarAsync())!;
        await using (var inject = new NpgsqlCommand("CREATE FUNCTION reporting.p25_reject_audit() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'synthetic rollback'; END $$; CREATE TRIGGER p25_reject_audit BEFORE INSERT ON reporting.audit_entries FOR EACH ROW EXECUTE FUNCTION reporting.p25_reject_audit()", sql)) await inject.ExecuteNonQueryAsync();
        using (var rejected = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/rooms/{roomId:D}/publication") { Content = JsonContent.Create(new { published = false, version = 4 }) })
        {
            rejected.Headers.Add("X-CSRF-TOKEN", await csrf()); using var response = await client.SendAsync(rejected);
            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        }
        Assert.Equal(roomVersion, await Version("rooms"));
        Assert.Equal(eventCount, (long)(await new NpgsqlCommand("SELECT count(*) FROM rooms.outbox_events", sql).ExecuteScalarAsync())!);
        await Task.Delay(1500); Assert.True(await cache.KeyExistsAsync(beforeUnpublish));
        await using (var removeTrigger = new NpgsqlCommand("DROP TRIGGER p25_reject_audit ON reporting.audit_entries", sql)) await removeTrigger.ExecuteNonQueryAsync();
        await Send(HttpMethod.Put, $"/api/v1/admin/rooms/{roomId:D}/publication", new { published = false, version = 4 }, HttpStatusCode.OK);
        await Deleted(beforeUnpublish); Assert.Empty((await Get()).GetProperty("items").EnumerateArray());
        await Send(HttpMethod.Put, $"/api/v1/admin/rooms/{roomId:D}/publication", new { published = true, version = 5 }, HttpStatusCode.OK);
        Assert.Single((await Get()).GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/v1/public/rooms?page=0")).StatusCode);
    }
}
