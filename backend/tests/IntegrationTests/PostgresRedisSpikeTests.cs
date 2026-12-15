using Hv.BuildingBlocks.Persistence;
using Hv.BuildingBlocks.Transactions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using StackExchange.Redis;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;
using Xunit;
using HospedajeVargas.Api.MigrationRunner;
using Hv.Reporting.Contracts;
using Hv.Reporting.Infrastructure;
using Hv.BuildingBlocks.Time;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace Hv.IntegrationTests;

public class PostgresRedisSpikeTests
{
    [Fact]
    public async Task Real_services_enforce_constraints_and_shared_rollback()
    {
        // Cada contenedor es efímero y sus puertos se vinculan solo a loopback.
        await using var postgres = new PostgreSqlBuilder().WithImage("postgres:18.1")
            .WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(create =>
            {
                foreach (var bindings in create.HostConfig.PortBindings.Values)
                    foreach (var binding in bindings) binding.HostIP = "127.0.0.1";
            }).Build();
        await using var redis = new RedisBuilder().WithImage("redis:8.2.3")
            .WithCreateParameterModifier(create =>
            {
                foreach (var bindings in create.HostConfig.PortBindings.Values)
                    foreach (var binding in bindings) binding.HostIP = "127.0.0.1";
            }).Build();
        await postgres.StartAsync();
        await redis.StartAsync();
        await VerifyApiReadiness(postgres.GetConnectionString());
        await using var conn = new NpgsqlConnection(postgres.GetConnectionString());
        await conn.OpenAsync();
        Assert.Equal(1, await new NpgsqlCommand("SELECT 1", conn).ExecuteScalarAsync());
        using var redisConnection = await ConnectionMultiplexer.ConnectAsync(redis.GetConnectionString());
        Assert.True((await redisConnection.GetDatabase().PingAsync()).TotalMilliseconds >= 0);
        foreach (var schema in SchemaNames.All)
            await new NpgsqlCommand($"CREATE SCHEMA \"{schema}\"", conn).ExecuteNonQueryAsync();
        const string setup = """
            CREATE EXTENSION btree_gist;
            CREATE TABLE reservations.parent (
              id uuid PRIMARY KEY, room_id uuid NOT NULL, period daterange NOT NULL,
              status text NOT NULL, UNIQUE (id, room_id, period, status));
            CREATE TABLE reservations.alloc (
              reservation_id uuid PRIMARY KEY, room_id uuid NOT NULL, period daterange NOT NULL,
              reservation_status text NOT NULL,
              active boolean GENERATED ALWAYS AS (reservation_status IN ('PENDIENTE','CONFIRMADA','CHECK_IN')) STORED,
              CONSTRAINT fk_parent FOREIGN KEY(reservation_id,room_id,period,reservation_status)
                REFERENCES reservations.parent(id,room_id,period,status) ON UPDATE CASCADE ON DELETE RESTRICT,
              CONSTRAINT no_overlap EXCLUDE USING gist(room_id WITH =,period WITH &&) WHERE(active));
            CREATE UNIQUE INDEX single_active_room ON rooms.test_unique(room_id) WHERE active;
            """;
        await new NpgsqlCommand("CREATE TABLE rooms.test_unique (room_id uuid NOT NULL, active boolean NOT NULL)", conn).ExecuteNonQueryAsync();
        await new NpgsqlCommand(setup, conn).ExecuteNonQueryAsync();
        var room = Guid.NewGuid();
        async Task Insert(DateOnly from, DateOnly to)
        {
            var id = Guid.NewGuid();
            await using var tx = await conn.BeginTransactionAsync();
            await using var cmd = new NpgsqlCommand("INSERT INTO reservations.parent VALUES (@id,@room,daterange(@a,@b,'[)'), 'PENDIENTE'); INSERT INTO reservations.alloc(reservation_id,room_id,period,reservation_status) VALUES (@id,@room,daterange(@a,@b,'[)'), 'PENDIENTE');", conn, tx);
            cmd.Parameters.AddWithValue("id", id); cmd.Parameters.AddWithValue("room", room);
            cmd.Parameters.AddWithValue("a", from); cmd.Parameters.AddWithValue("b", to);
            await cmd.ExecuteNonQueryAsync(); await tx.CommitAsync();
        }
        await Insert(new DateOnly(2027, 1, 10), new DateOnly(2027, 1, 12));
        await Insert(new DateOnly(2027, 1, 12), new DateOnly(2027, 1, 14));
        var overlap = await Assert.ThrowsAsync<PostgresException>(() => Insert(new DateOnly(2027, 1, 11), new DateOnly(2027, 1, 13)));
        Assert.Equal("23P01", overlap.SqlState);
        Assert.Equal(2L, await new NpgsqlCommand("SELECT count(*) FROM reservations.alloc WHERE active", conn).ExecuteScalarAsync());
        await new NpgsqlCommand("UPDATE reservations.parent SET status='CANCELADA' WHERE period = daterange('2027-01-10','2027-01-12','[)')", conn).ExecuteNonQueryAsync();
        Assert.Equal(1L, await new NpgsqlCommand("SELECT count(*) FROM reservations.alloc WHERE active", conn).ExecuteScalarAsync());
        var invalidFk = await Assert.ThrowsAsync<PostgresException>(() => new NpgsqlCommand($"INSERT INTO reservations.alloc VALUES ('{Guid.NewGuid()}','{room}', daterange('2027-02-01','2027-02-02','[)'), 'PENDIENTE')", conn).ExecuteNonQueryAsync());
        Assert.Equal("23503", invalidFk.SqlState);
        await new NpgsqlCommand($"INSERT INTO rooms.test_unique VALUES ('{room}',true),('{room}',false)", conn).ExecuteNonQueryAsync();
        var duplicate = await Assert.ThrowsAsync<PostgresException>(() => new NpgsqlCommand($"INSERT INTO rooms.test_unique VALUES ('{room}',true)", conn).ExecuteNonQueryAsync());
        Assert.Equal("23505", duplicate.SqlState);
        await new NpgsqlCommand("CREATE TABLE billing.spike(id integer PRIMARY KEY); CREATE TABLE reporting.spike(id integer PRIMARY KEY)", conn).ExecuteNonQueryAsync();
        var options = new DbContextOptionsBuilder<SpikeContext>().UseNpgsql(conn).Options;
        await using var first = new SpikeContext(options);
        await using var second = new SpikeContext(options);
        await Assert.ThrowsAsync<InvalidOperationException>(() => SharedUnitOfWork.ExecuteAsync(conn, [first, second], async ct =>
        {
            await first.Database.ExecuteSqlRawAsync("INSERT INTO billing.spike VALUES (1)", ct);
            await second.Database.ExecuteSqlRawAsync("INSERT INTO reporting.spike VALUES (1)", ct);
            throw new InvalidOperationException("Fallo deliberado");
        }));
        Assert.Equal(0L, await new NpgsqlCommand("SELECT (SELECT count(*) FROM billing.spike) + (SELECT count(*) FROM reporting.spike)", conn).ExecuteScalarAsync());
        await SharedUnitOfWork.ExecuteAsync(conn, [first, second], async ct =>
        {
            await first.Database.ExecuteSqlRawAsync("INSERT INTO billing.spike VALUES (2)", ct);
            await second.Database.ExecuteSqlRawAsync("INSERT INTO reporting.spike VALUES (2)", ct);
        });
        Assert.Equal(2L, await new NpgsqlCommand("SELECT (SELECT count(*) FROM billing.spike) + (SELECT count(*) FROM reporting.spike)", conn).ExecuteScalarAsync());
        var identityOptions = new DbContextOptionsBuilder<IdentitySpikeContext>().UseNpgsql(conn).Options;
        await using var identity = new IdentitySpikeContext(identityOptions);
        Assert.Contains(identity.Model.GetEntityTypes(), e => e.ClrType == typeof(IdentityUser<Guid>));
        Assert.Contains(identity.Model.GetEntityTypes(), e => e.ClrType == typeof(IdentityRole<Guid>));
        Assert.Equal(7, identity.Model.GetEntityTypes().Count());
        await new NpgsqlCommand(identity.Database.GenerateCreateScript(), conn).ExecuteNonQueryAsync();
        Assert.Equal(7L, await new NpgsqlCommand("SELECT count(*) FROM information_schema.tables WHERE table_schema='identity' AND table_type='BASE TABLE'", conn).ExecuteScalarAsync());
        // Fixture mínimo para a FK: Identity de negócio ainda não foi implementado.
        await new NpgsqlCommand("CREATE TABLE identity.users (id uuid PRIMARY KEY); CREATE ROLE hv_runtime NOLOGIN", conn).ExecuteNonQueryAsync();
        await using var auditConnection = new NpgsqlConnection(postgres.GetConnectionString());
        var auditOptions = new DbContextOptionsBuilder<ReportingDbContext>()
            .UseNpgsql(auditConnection, options => options.MigrationsHistoryTable("__reporting_migrations", "reporting")).Options;
        await using var auditContext = new ReportingDbContext(auditOptions);
        await ReleaseMigrationRunner.RunAsync(auditConnection, [auditContext]);
        Assert.Equal(true, await new NpgsqlCommand("SELECT has_table_privilege('hv_runtime','reporting.audit_entries','INSERT') AND NOT has_table_privilege('hv_runtime','reporting.audit_entries','UPDATE') AND NOT has_table_privilege('hv_runtime','reporting.audit_entries','DELETE')", conn).ExecuteScalarAsync());
        var auditWriter = new AuditWriter(auditContext, new SystemClock(TimeProvider.System), NullLogger<AuditWriter>.Instance);
        var facts = new AuditFacts(null, AuditRole.SYSTEM, AuditAction.RESOURCE_CHANGED, Guid.NewGuid(), Guid.NewGuid());
        await auditConnection.OpenAsync();
        await SharedUnitOfWork.ExecuteAsync(auditConnection, [auditContext], ct => auditWriter.AppendSuccessAsync(facts, ct));
        Assert.Equal(1L, await new NpgsqlCommand("SELECT count(*) FROM reporting.audit_entries WHERE outcome='SUCCESS'", conn).ExecuteScalarAsync());
        await using var businessContext = new SpikeContext(new DbContextOptionsBuilder<SpikeContext>().UseNpgsql(auditConnection).Options);
        await Assert.ThrowsAsync<InvalidOperationException>(() => SharedUnitOfWork.ExecuteAsync(auditConnection, [businessContext, auditContext], async ct =>
        {
            await businessContext.Database.ExecuteSqlRawAsync("INSERT INTO billing.spike VALUES (3)", ct);
            await auditWriter.AppendSuccessAsync(facts, ct);
            throw new InvalidOperationException("Fallo deliberado de operación");
        }));
        Assert.Equal(1L, await new NpgsqlCommand("SELECT count(*) FROM reporting.audit_entries WHERE outcome='SUCCESS'", conn).ExecuteScalarAsync());
        Assert.Equal(0L, await new NpgsqlCommand("SELECT count(*) FROM billing.spike WHERE id=3", conn).ExecuteScalarAsync());
        Assert.True(await auditWriter.AppendRejectionAsync(facts));
        Assert.Equal(1L, await new NpgsqlCommand("SELECT count(*) FROM reporting.audit_entries WHERE outcome='REJECTED'", conn).ExecuteScalarAsync());
        Assert.Equal(0L, await new NpgsqlCommand("SELECT count(*) FROM reporting.audit_entries WHERE change_summary IS NOT NULL", conn).ExecuteScalarAsync());
        var unavailableOptions = new DbContextOptionsBuilder<ReportingDbContext>().UseNpgsql(
            new NpgsqlConnectionStringBuilder { Host = "127.0.0.1", Port = 1, Username = "test", Password = Guid.NewGuid().ToString("N"), Database = "test", Timeout = 1 }.ConnectionString).Options;
        await using var unavailableContext = new ReportingDbContext(unavailableOptions);
        var unavailableWriter = new AuditWriter(unavailableContext, new SystemClock(TimeProvider.System), NullLogger<AuditWriter>.Instance);
        Assert.False(await unavailableWriter.AppendRejectionAsync(facts));
        await new NpgsqlCommand("CREATE SCHEMA migration_spike", conn).ExecuteNonQueryAsync();
        await using var migrationConnection1 = new NpgsqlConnection(postgres.GetConnectionString());
        await using var migrationConnection2 = new NpgsqlConnection(postgres.GetConnectionString());
        static MigrationSpikeContext CreateMigrationContext(NpgsqlConnection connection) => new(
            new DbContextOptionsBuilder<MigrationSpikeContext>()
                .UseNpgsql(connection, options => options.MigrationsHistoryTable("__spike_history", "migration_spike"))
                .Options);
        await using var migrationContext1 = CreateMigrationContext(migrationConnection1);
        await using var migrationContext2 = CreateMigrationContext(migrationConnection2);
        await Task.WhenAll(
            ReleaseMigrationRunner.RunAsync(migrationConnection1, [migrationContext1]),
            ReleaseMigrationRunner.RunAsync(migrationConnection2, [migrationContext2]));
        Assert.Equal(1L, await new NpgsqlCommand("SELECT count(*) FROM migration_spike.__spike_history", conn).ExecuteScalarAsync());
    }
    private static async Task VerifyApiReadiness(string connectionString)
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "HospedajeVargas.sln"))) root = root.Parent;
        Assert.NotNull(root);
        var dll = Path.Combine(root!.FullName, "src", "HospedajeVargas.Api", "bin", "Debug", "net10.0", "HospedajeVargas.Api.dll");
        Assert.True(File.Exists(dll), "Compilar el host antes de ejecutar integración.");
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        var start = new ProcessStartInfo("dotnet") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
        start.ArgumentList.Add(dll);
        start.Environment["ASPNETCORE_URLS"] = $"http://127.0.0.1:{port}";
        start.Environment["ConnectionStrings__Database"] = connectionString;
        using var process = Process.Start(start) ?? throw new InvalidOperationException("No se pudo iniciar el host de prueba.");
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            HttpResponseMessage? response = null;
            for (var attempt = 0; attempt < 30 && response is null; attempt++)
            {
                if (process.HasExited) throw new InvalidOperationException("El host de prueba terminó inesperadamente.");
                try { response = await http.GetAsync($"http://127.0.0.1:{port}/health/ready"); }
                catch (HttpRequestException) { await Task.Delay(250); }
                catch (TaskCanceledException) { await Task.Delay(250); }
            }
            Assert.NotNull(response);
            using (response) Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        finally
        {
            if (!process.HasExited) { process.Kill(entireProcessTree: true); await process.WaitForExitAsync(); }
        }
    }
    private sealed class SpikeContext(DbContextOptions<SpikeContext> options) : DbContext(options);
    private sealed class IdentitySpikeContext(DbContextOptions<IdentitySpikeContext> options)
        : IdentityDbContext<IdentityUser<Guid>, IdentityRole<Guid>, Guid>(options)
    {
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.HasDefaultSchema("identity");
        }
    }
}

public sealed class MigrationSpikeContext(DbContextOptions<MigrationSpikeContext> options) : DbContext(options);

[DbContext(typeof(MigrationSpikeContext))]
[Migration("202612100001_SpikeOnly")]
public sealed class SpikeOnlyMigration : Migration
{
    protected override void Up(MigrationBuilder builder) =>
        builder.Sql("CREATE TABLE migration_spike.runner_check(id integer PRIMARY KEY)");
    protected override void Down(MigrationBuilder builder) =>
        builder.Sql("DROP TABLE migration_spike.runner_check");
}
