using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Hv.IntegrationTests;
public sealed partial class HttpsCsrfTests
{
    [Fact]
    public async Task Reporting_and_audit_endpoints_restrict_roles_and_record_rate_and_denial()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await IdentityMigrationTests.MigrateWithHostAsync(db);
        var password=Guid.NewGuid().ToString("N");await InitialAdministratorTests.RunBootstrap(db,password);
        var historical=Guid.NewGuid();
        await using(var before=new NpgsqlConnection(db))
        {
            await before.OpenAsync();await using var insert=new NpgsqlCommand("INSERT INTO reporting.audit_entries(id,actor_id,role,action,resource_id,at,outcome,correlation_id) VALUES(@id,NULL,'SYSTEM','RESOURCE_CHANGED',NULL,clock_timestamp(),'SUCCESS',@correlation)",before);
            insert.Parameters.AddWithValue("id",historical);insert.Parameters.AddWithValue("correlation",Guid.NewGuid().ToString());await insert.ExecuteNonQueryAsync();
        }
        using var rsa=RSA.Create(2048);var csr=new CertificateRequest("CN=localhost",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        using var cert=csr.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2),DateTimeOffset.UtcNow.AddHours(1));
        var dir=Directory.CreateTempSubdirectory("hv-reports-");var ring=Directory.CreateDirectory(Path.Combine(dir.FullName,"keys")).FullName;var pfx=Path.Combine(dir.FullName,"temporary.pfx");
        System.Diagnostics.Process? host=null;
        try
        {
            await File.WriteAllBytesAsync(pfx,cert.Export(X509ContentType.Pfx,password));var port=FreePort();host=StartHost(port,pfx,password,ring,db);
            using var handler=new HttpClientHandler{ServerCertificateCustomValidationCallback=(_,c,_,_)=>c?.GetCertHashString()==cert.GetCertHashString()};
            using var client=new HttpClient(handler){BaseAddress=new Uri($"https://127.0.0.1:{port}/api/v1/")};await WaitReady(client,port,host);
            Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync("admin/reports/revenue?from=2025-01-01&to=2025-01-02")).StatusCode);
            async Task<string> Token()=>(await client.GetFromJsonAsync<JsonElement>("auth/csrf")).GetProperty("requestToken").GetString()!;
            async Task<HttpResponseMessage> Send(HttpMethod method,string path,object body)
            { using var request=new HttpRequestMessage(method,path){Content=JsonContent.Create(body)};request.Headers.Add("X-CSRF-TOKEN",await Token());return await client.SendAsync(request); }
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Post,"auth/login",new {email="admin@example.test",password})).StatusCode);
            var occupancy=await client.GetFromJsonAsync<JsonElement>("admin/reports/occupancy?from=2025-01-01&to=2025-01-02");
            Assert.Equal(JsonValueKind.Null,occupancy.GetProperty("percentage").ValueKind);
            var revenue=await client.GetFromJsonAsync<JsonElement>("admin/reports/revenue?from=2025-01-01&to=2025-01-02");
            Assert.Equal("SIMULADO",revenue.GetProperty("mode").GetString());Assert.Equal("PEN",revenue.GetProperty("currency").GetString());
            var reservations=await client.GetFromJsonAsync<JsonElement>("admin/reports/reservations?from=2025-01-01&to=2025-01-02&channel=TELEFONICO");
            Assert.Empty(reservations.GetProperty("groups").EnumerateArray());
            using var type=await Send(HttpMethod.Post,"admin/room-types",new {name="Reporte",description="Sintético",capacity=2});Assert.Equal(HttpStatusCode.Created,type.StatusCode);
            var typeId=(await type.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
            using var rate=await Send(HttpMethod.Put,$"admin/room-types/{typeId}/base-rate",new {amount="100.00",expectedVersion=0});Assert.Equal(HttpStatusCode.OK,rate.StatusCode);
            var correlation=Assert.Single(rate.Headers.GetValues("X-Correlation-ID"));
            var audit=await client.GetFromJsonAsync<JsonElement>("admin/audit?action=RATE_BASE_UPDATE");
            var entry=Assert.Single(audit.GetProperty("items").EnumerateArray());Assert.Equal(correlation,entry.GetProperty("correlationId").GetString());Assert.Equal("SUCCESS",entry.GetProperty("result").GetString());
            var old=await client.GetFromJsonAsync<JsonElement>("admin/audit?action=RESOURCE_CHANGED");
            Assert.Contains(old.GetProperty("items").EnumerateArray(),x=>x.GetProperty("id").GetGuid()==historical);
            Assert.Equal(HttpStatusCode.BadRequest,(await client.GetAsync("admin/reports/occupancy?from=2025-01-02&to=2025-01-01")).StatusCode);
            Assert.Equal(HttpStatusCode.Created,(await Send(HttpMethod.Post,"admin/users",new {name="Recepción sintética",email="staff@example.test",password,role="RECEPTIONIST"})).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent,(await Send(HttpMethod.Post,"auth/logout",new {})).StatusCode);
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Post,"auth/login",new {email="staff@example.test",password})).StatusCode);
            using var denied=await client.GetAsync("admin/audit");Assert.Equal(HttpStatusCode.Forbidden,denied.StatusCode);
            var deniedCorrelation=Assert.Single(denied.Headers.GetValues("X-Correlation-ID"));
            await using var sql=new NpgsqlConnection(db);await sql.OpenAsync();await using var query=new NpgsqlCommand("SELECT count(*) FROM reporting.audit_entries WHERE action='AUTHORIZATION_DENIED' AND outcome='REJECTED' AND correlation_id=@correlation",sql);query.Parameters.AddWithValue("correlation",deniedCorrelation);
            Assert.Equal(1L,await query.ExecuteScalarAsync());
        }
        finally{Stop(host);try{dir.Delete(true);}catch(IOException){}catch(UnauthorizedAccessException){}}
    }
}
