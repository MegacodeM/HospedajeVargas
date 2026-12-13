using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using Npgsql;
using SkiaSharp;
using StackExchange.Redis;
using Testcontainers.Redis;
using Xunit;
namespace Hv.IntegrationTests;
public sealed partial class HttpsCsrfTests
{
    private static async Task P25BReservationScenario(HttpClient admin, X509Certificate2 cert, string password, NpgsqlConnection sql, IDatabase cache, RedisContainer redis)
    {
        // Fixture sintético aislado; las consultas de comprobación posteriores son solo SELECT.
        await using (var seed = new NpgsqlCommand("INSERT INTO website.policies VALUES('p25b-fixture',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp()); INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('p25b-fixture',1,'Contenido sintético','Condiciones sintéticas')", sql)) await seed.ExecuteNonQueryAsync();
        async Task<JsonElement> Get(HttpClient client, string path) => await client.GetFromJsonAsync<JsonElement>("/api/v1/" + path);
        async Task<string> Token(HttpClient client) => (await Get(client, "auth/csrf")).GetProperty("requestToken").GetString()!;
        async Task<(HttpStatusCode,JsonElement)> Send(HttpClient client,HttpMethod method,string path,object body,bool keyed=false)
        {
            using var req=new HttpRequestMessage(method,"/api/v1/"+path){Content=JsonContent.Create(body)};
            req.Headers.Add("X-CSRF-TOKEN",await Token(client)); if(keyed)req.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString("D"));
            using var res=await client.SendAsync(req); return (res.StatusCode,res.IsSuccessStatusCode && res.StatusCode!=HttpStatusCode.NoContent?await res.Content.ReadFromJsonAsync<JsonElement>():default);
        }
        async Task<long> Scalar(string query) { await using var command=new NpgsqlCommand(query,sql); return (long)(await command.ExecuteScalarAsync())!; }
        Assert.Equal(HttpStatusCode.OK,(await Send(admin,HttpMethod.Post,"auth/login",new {email="admin@example.test",password})).Item1);
        Assert.Equal(HttpStatusCode.Created,(await Send(admin,HttpMethod.Post,"admin/users",new {name="Recepción sintética",email="p25b@example.test",password,role="RECEPTIONIST"})).Item1);
        var type=await Send(admin,HttpMethod.Post,"admin/room-types",new {name="P25B",description="Cuarto sintético",capacity=2}); Assert.Equal(HttpStatusCode.Created,type.Item1); var typeId=type.Item2.GetProperty("id").GetGuid();
        var room=await Send(admin,HttpMethod.Post,"admin/rooms",new {number="P25B",typeId,capacity=2,initialCleaning="LIMPIA",inspectionConfirmed=true}); Assert.Equal(HttpStatusCode.Created,room.Item1); var roomId=room.Item2.GetProperty("id").GetGuid();
        using var bitmap=new SKBitmap(4,4);bitmap.Erase(SKColors.Blue);using var image=SKImage.FromBitmap(bitmap);using var png=image.Encode(SKEncodedImageFormat.Png,90);
        using(var form=new MultipartFormDataContent())
        using(var req=new HttpRequestMessage(HttpMethod.Put,$"/api/v1/admin/rooms/{roomId:D}/photo"))
        {form.Add(new ByteArrayContent(png.ToArray()),"file","fixture.png");form.Add(new StringContent("1"),"version");req.Content=form;req.Headers.Add("X-CSRF-TOKEN",await Token(admin)); using var response=await admin.SendAsync(req);Assert.Equal(HttpStatusCode.OK,response.StatusCode);}
        Assert.Equal(HttpStatusCode.OK,(await Send(admin,HttpMethod.Put,$"admin/room-types/{typeId:D}/base-rate",new {amount="100.00",expectedVersion=0})).Item1);
        Assert.Equal(HttpStatusCode.OK,(await Send(admin,HttpMethod.Put,$"admin/rooms/{roomId:D}/publication",new {published=true,version=2})).Item1);
        var catalog=await Get(admin,"public/rooms"); Assert.Single(catalog.GetProperty("items").EnumerateArray());
        var roomsVersion=await Scalar("SELECT version FROM rooms.projection_versions WHERE name='catalog'"); var billingVersion=await Scalar("SELECT version FROM billing.projection_versions WHERE name='catalog'");
        var hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("list:1:20::"))).ToLowerInvariant();var oldKey=$"hv:testing:catalog:{roomsVersion}:{billingVersion}:{hash}";
        var oldValue=await cache.StringGetAsync(oldKey);Assert.True(oldValue.HasValue);
        Assert.Equal(HttpStatusCode.OK,(await Send(admin,HttpMethod.Put,$"admin/room-types/{typeId:D}/base-rate",new {amount="120.00",expectedVersion=1})).Item1);
        for(var i=0;i<60 && await cache.KeyExistsAsync(oldKey);i++)await Task.Delay(200);Assert.False(await cache.KeyExistsAsync(oldKey));
        await cache.StringSetAsync(oldKey,oldValue,TimeSpan.FromMinutes(5)); Assert.True(await cache.KeyExistsAsync(oldKey));
        using var handler=new HttpClientHandler{ServerCertificateCustomValidationCallback=(_,c,_,_)=>c?.GetCertHashString()==cert.GetCertHashString()};
        using var other=new HttpClient(handler){BaseAddress=admin.BaseAddress,Timeout=TimeSpan.FromSeconds(10)};
        Assert.Equal(HttpStatusCode.OK,(await Send(other,HttpMethod.Post,"auth/login",new {email="p25b@example.test",password})).Item1);
        var day=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow,TimeZoneInfo.FindSystemTimeZoneById("America/Lima")).DateTime).AddDays(20);
        async Task<string> Quote(HttpClient client,DateOnly date) => (await Get(client,$"operations/quote?roomId={roomId:D}&arrival={date:yyyy-MM-dd}&departure={date.AddDays(2):yyyy-MM-dd}&guests=1")).GetProperty("quoteToken").GetString()!;
        object Body(DateOnly date,string quote)=>new {roomId,arrival=date,departure=date.AddDays(2),guests=1,quoteToken=quote,guestName="Huésped sintético",contact=new {email="synthetic@example.test",phone=(string?)null},channel="PRESENCIAL",contactName="Contacto sintético"};
        var adminQuote=await Quote(admin,day);var otherQuote=await Quote(other,day);var adjacentQuote=await Quote(other,day.AddDays(2));
        var first=await Send(admin,HttpMethod.Post,"operations/reservations",Body(day,adminQuote),true);Assert.Equal(HttpStatusCode.Created,first.Item1);var reservation=first.Item2.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Created,(await Send(admin,HttpMethod.Post,$"reservations/{reservation:D}/payments",new {scenario="STANDARD_DEMO"},true)).Item1);
        Assert.True(await cache.KeyExistsAsync(oldKey));
        var availability=await Get(other,$"public/availability?arrival={day:yyyy-MM-dd}&departure={day.AddDays(2):yyyy-MM-dd}&guests=1");Assert.Empty(availability.GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.Conflict,(await Send(other,HttpMethod.Post,"operations/reservations",Body(day,otherQuote),true)).Item1);
        await redis.StopAsync();
        Assert.Single((await Get(other,"public/rooms")).GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.Conflict,(await Send(other,HttpMethod.Post,"operations/reservations",Body(day,otherQuote),true)).Item1);
        Assert.Equal(HttpStatusCode.Created,(await Send(other,HttpMethod.Post,"operations/reservations",Body(day.AddDays(2),adjacentQuote),true)).Item1);
        Assert.Equal(0,await Scalar("SELECT count(*) FROM reservations.room_allocations a JOIN reservations.room_allocations b ON a.room_id=b.room_id AND a.reservation_id<b.reservation_id AND a.active AND b.active AND a.period && b.period"));
        Assert.Equal(1,await Scalar($"SELECT count(*) FROM reservations.reservations WHERE room_id='{roomId:D}' AND period && daterange('{day:yyyy-MM-dd}','{day.AddDays(2):yyyy-MM-dd}','[)')"));
        Assert.Equal(1,await Scalar($"SELECT count(*) FROM reservations.reservations WHERE id='{reservation:D}' AND status='CONFIRMADA'"));
        Assert.Equal(1,await Scalar($"SELECT count(*) FROM billing.payment_attempts WHERE reservation_id='{reservation:D}' AND status='APROBADO'"));
        Assert.Equal(0,await Scalar("SELECT count(*) FROM (SELECT reservation_id FROM billing.payment_attempts WHERE status='APROBADO' GROUP BY reservation_id HAVING count(*)>1) duplicate"));
        await redis.StartAsync();var recovered=false;
        for(var i=0;i<80 && !recovered;i++) { try {await Get(admin,"public/rooms"); recovered=await cache.PingAsync().WaitAsync(TimeSpan.FromSeconds(1))<TimeSpan.FromSeconds(1);} catch(Exception e) when(e is RedisException or TimeoutException){} if(!recovered)await Task.Delay(200); }
        Assert.True(recovered);
    }
}
