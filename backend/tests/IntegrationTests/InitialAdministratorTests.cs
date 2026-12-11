using System.Diagnostics;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Hv.IntegrationTests;

public sealed class InitialAdministratorTests
{
    [Fact]
    public async Task Concurrent_bootstrap_is_idempotent_and_audited()
    {
        await using var postgres = new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(create => { foreach (var bindings in create.HostConfig.PortBindings.Values) foreach (var binding in bindings) binding.HostIP = "127.0.0.1"; }).Build();
        await postgres.StartAsync();
        var connectionString = postgres.GetConnectionString();
        await IdentityMigrationTests.MigrateWithHostAsync(connectionString);
        await Task.WhenAll(RunBootstrap(connectionString, Guid.NewGuid().ToString("N")), RunBootstrap(connectionString, Guid.NewGuid().ToString("N")));
        await RunBootstrap(connectionString, Guid.NewGuid().ToString("N"));
        await using var connection = new NpgsqlConnection(connectionString); await connection.OpenAsync();
        await using var count = new NpgsqlCommand("SELECT count(*) FROM identity.users u JOIN identity.user_roles ur ON u.id=ur.user_id JOIN identity.roles r ON ur.role_id=r.id WHERE r.name='ADMIN'", connection);
        Assert.Equal(1L, (long)(await count.ExecuteScalarAsync())!);
        await using var audit = new NpgsqlCommand("SELECT count(*) FROM reporting.audit_entries WHERE role='SYSTEM' AND outcome='SUCCESS'", connection);
        Assert.Equal(1L, (long)(await audit.ExecuteScalarAsync())!);
    }

    internal static async Task RunBootstrap(string connectionString, string password)
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "HospedajeVargas.sln"))) root = root.Parent;
        Assert.NotNull(root);
            var start = new ProcessStartInfo("dotnet") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = root.FullName };
            start.ArgumentList.Add(Path.Combine(root.FullName, "src", "HospedajeVargas.Api", "bin", "Debug", "net10.0", "HospedajeVargas.Api.dll"));
            start.ArgumentList.Add("--bootstrap-admin");
            start.Environment["ConnectionStrings__Database"] = connectionString;
            start.Environment["Identity__Bootstrap__Name"] = "Administrador sintético";
            start.Environment["Identity__Bootstrap__Email"] = "admin@example.test";
            start.Environment["Identity__Bootstrap__Password"] = password;
            using var process = Process.Start(start)!;
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            await stdout; await stderr;
            Assert.Equal(0, process.ExitCode);
    }
}
