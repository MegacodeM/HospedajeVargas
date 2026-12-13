using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;
namespace Hv.IntegrationTests;
public sealed partial class HttpsCsrfTests
{
    private static async Task P25CLighthouseScenario(HttpClient client,string password,int port,string root)
    {
        async Task<JsonElement> Get(string path)=>await client.GetFromJsonAsync<JsonElement>("/api/v1/"+path);
        async Task<string> Token()=>(await Get("auth/csrf")).GetProperty("requestToken").GetString()!;
        async Task<JsonElement> Send(HttpMethod method,string path,object data,HttpStatusCode expected)
        {
            using var req=new HttpRequestMessage(method,"/api/v1/"+path){Content=JsonContent.Create(data)};req.Headers.Add("X-CSRF-TOKEN",await Token());using var response=await client.SendAsync(req);Assert.Equal(expected,response.StatusCode);return await response.Content.ReadFromJsonAsync<JsonElement>();
        }
        await Send(HttpMethod.Post,"auth/login",new {email="admin@example.test",password},HttpStatusCode.OK);
        var site=(await Get("public/website")).GetProperty("site");
        await Send(HttpMethod.Put,"admin/website/general",new {name=site.GetProperty("name").GetString(),title="Portada sintética P25B",description=site.GetProperty("description").GetString(),version=site.GetProperty("version").GetInt64()},HttpStatusCode.OK);
        site=(await Get("public/website")).GetProperty("site");
        var fixture=Path.Combine(root,"docs","evidencias","t25","p25-b","portada-fixture-3972f7e3-991c-46ef-a09e-50477858bb7c.png");
        using(var form=new MultipartFormDataContent())using(var req=new HttpRequestMessage(HttpMethod.Put,"/api/v1/admin/website/cover"))
        {form.Add(new ByteArrayContent(await File.ReadAllBytesAsync(fixture)),"file","fixture.png");form.Add(new StringContent(site.GetProperty("version").GetInt64().ToString()),"version");req.Content=form;req.Headers.Add("X-CSRF-TOKEN",await Token());using var response=await client.SendAsync(req);Assert.Equal(HttpStatusCode.OK,response.StatusCode);}
        await Send(HttpMethod.Post,"admin/website/services",new {name="Servicio sintético P25B",description="Servicio de prueba",published=true},HttpStatusCode.Created);
        var start=new ProcessStartInfo("node"){WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};start.ArgumentList.Add(Path.Combine(root,"frontend","tests","p25c-lighthouse.cjs"));start.Environment["P25C_API_PORT"]=port.ToString();
        using var process=Process.Start(start)!;var stdout=process.StandardOutput.ReadToEndAsync();var stderr=process.StandardError.ReadToEndAsync();using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(6));
        try{await process.WaitForExitAsync(timeout.Token);}catch(OperationCanceledException){process.Kill(true);throw;}
        var output=await stdout;var errors=await stderr;await File.WriteAllTextAsync(Path.Combine(root,"docs","evidencias","t25","p25-c",$"lighthouse-run-{Guid.NewGuid():N}.txt"),output+"\n"+errors);
        Assert.True(process.ExitCode==0,$"Lighthouse falló: {errors}");
    }
}
