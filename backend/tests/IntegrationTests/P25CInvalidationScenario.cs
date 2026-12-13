using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;
using StackExchange.Redis;
using Xunit;
namespace Hv.IntegrationTests;
public sealed partial class HttpsCsrfTests
{
    private static async Task P25CInvalidationScenario(HttpClient client,string password,NpgsqlConnection sql,IDatabase cache)
    {
        async Task<JsonElement> Get(string path)=>await client.GetFromJsonAsync<JsonElement>("/api/v1/"+path);
        async Task<string> Token()=>(await Get("auth/csrf")).GetProperty("requestToken").GetString()!;
        async Task<HttpStatusCode> Send(HttpMethod method,string path,object body)
        {
            using var request=new HttpRequestMessage(method,"/api/v1/"+path){Content=JsonContent.Create(body)};request.Headers.Add("X-CSRF-TOKEN",await Token());
            using var response=await client.SendAsync(request);return response.StatusCode;
        }
        async Task<(string State,int Attempts,string? Error)> Delivery()
        {
            await using var cmd=new NpgsqlCommand("SELECT state,attempts,last_error_code FROM website.outbox_deliveries WHERE consumer='CacheInvalidation' ORDER BY next_attempt_at DESC LIMIT 1",sql);
            await using var reader=await cmd.ExecuteReaderAsync();return await reader.ReadAsync()?(reader.GetString(0),reader.GetInt32(1),reader.IsDBNull(2)?null:reader.GetString(2)):("NONE",0,null);
        }
        var before=await Get("public/website");var site=before.GetProperty("site");var oldKey="hv:testing:website:1";
        Assert.True(await cache.KeyExistsAsync(oldKey));var oldValue=(string)(await cache.StringGetAsync(oldKey))!;
        Assert.Equal(HttpStatusCode.OK,await Send(HttpMethod.Post,"auth/login",new {email="admin@example.test",password}));
        await cache.ExecuteAsync("ACL","SETUSER","default","-del","-unlink"); // GET/SET siguen operativos.
        try
        {
            await Assert.ThrowsAsync<RedisServerException>(()=>cache.KeyDeleteAsync(oldKey));
            Assert.Equal(HttpStatusCode.OK,await Send(HttpMethod.Put,"admin/website/general",new {name=site.GetProperty("name").GetString(),title="P25C versión vigente",description=site.GetProperty("description").GetString(),version=site.GetProperty("version").GetInt64()}));
            await using(var version=new NpgsqlCommand("SELECT version FROM website.projection_versions WHERE name='website'",sql)) Assert.Equal(2L,(long)(await version.ExecuteScalarAsync())!);
            (string State,int Attempts,string? Error) failed=default;
            for(var i=0;i<60;i++){failed=await Delivery();if(failed.State=="PENDING"&&failed.Attempts>=1&&failed.Error=="HANDLER_FAILURE")break;await Task.Delay(200);}
            Assert.Equal("PENDING",failed.State);Assert.True(failed.Attempts>=1);Assert.Equal("HANDLER_FAILURE",failed.Error);
            Assert.Equal(oldValue,(string)(await cache.StringGetAsync(oldKey))!);
            Assert.Equal("P25C versión vigente",(await Get("public/website")).GetProperty("site").GetProperty("title").GetString());
            Assert.True(await cache.KeyExistsAsync("hv:testing:website:2"));
        }
        finally { await cache.ExecuteAsync("ACL","SETUSER","default","+del","+unlink"); }
        (string State,int Attempts,string? Error) done=default;
        for(var i=0;i<100;i++){done=await Delivery();if(done.State=="DELIVERED")break;await Task.Delay(200);}
        Assert.Equal("DELIVERED",done.State);Assert.True(done.Attempts>=2);Assert.False(await cache.KeyExistsAsync(oldKey));
        Assert.Equal("P25C versión vigente",(await Get("public/website")).GetProperty("site").GetProperty("title").GetString());
    }
}
