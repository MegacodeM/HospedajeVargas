using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;
using StackExchange.Redis;
using Xunit;
namespace Hv.IntegrationTests;
public sealed partial class HttpsCsrfTests
{
    private static async Task P25BWebsiteScenario(HttpClient client,string password,NpgsqlConnection sql,IDatabase cache,int port,string root)
    {
        await client.GetFromJsonAsync<JsonElement>("/api/v1/public/website");
        Assert.True(await cache.KeyExistsAsync("hv:testing:website:1")); Assert.True(await cache.KeyExistsAsync("hv:testing:services:1"));
        var start=new ProcessStartInfo("node") {WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
        start.ArgumentList.Add(Path.Combine(root,"frontend","tests","p25b-e2e.cjs"));
        start.Environment["P25B_API_PORT"]=port.ToString();start.Environment["P25B_ADMIN_PASSWORD"]=password;
        using var process=Process.Start(start)!;var stdout=process.StandardOutput.ReadToEndAsync();var stderr=process.StandardError.ReadToEndAsync();
        using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(8));
        try { await process.WaitForExitAsync(timeout.Token); } catch(OperationCanceledException) { process.Kill(true);throw; }
        var output=await stdout;var errors=await stderr;
        await File.WriteAllTextAsync(Path.Combine(root,"docs","evidencias","t25","p25-b",$"browser-lighthouse-{Guid.NewGuid():N}.txt"),output+"\n"+errors);
        Assert.True(process.ExitCode==0,$"Prueba de navegador/Lighthouse falló: {errors}");
        async Task<long> Scalar(string q) {await using var cmd=new NpgsqlCommand(q,sql);return (long)(await cmd.ExecuteScalarAsync())!;}
        Assert.Equal(1,await Scalar("SELECT count(*) FROM website.site_settings WHERE title='Portada sintética P25B' AND cover_id IS NOT NULL"));
        Assert.Equal(1,await Scalar("SELECT count(*) FROM website.services WHERE name='Servicio sintético P25B' AND published"));
        Assert.True(await Scalar("SELECT version FROM website.projection_versions WHERE name='website'")>1);
        Assert.True(await Scalar("SELECT version FROM website.projection_versions WHERE name='services'")>1);
        for(var i=0;i<60 && (await cache.KeyExistsAsync("hv:testing:website:1") || await cache.KeyExistsAsync("hv:testing:services:1"));i++) await Task.Delay(200);
        Assert.False(await cache.KeyExistsAsync("hv:testing:website:1"));Assert.False(await cache.KeyExistsAsync("hv:testing:services:1"));
    }
}
