using HospedajeVargas.Api.MigrationRunner;
using Hv.BuildingBlocks.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Xunit;

namespace Hv.UnitTests;

public class OutboxMigrationGuardTests
{
    [Fact]
    public async Task Rejects_future_outbox_migration_without_snapshot_before_opening_connection()
    {
        await using var connection = new NpgsqlConnection("Host=127.0.0.1;Port=1;Database=irrelevant");
        await using var context = new GuardContext(new DbContextOptionsBuilder<GuardContext>().UseNpgsql(connection).Options);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => ReleaseMigrationRunner.RunAsync(connection, [context]));
        Assert.Contains("snapshot", error.Message);
        Assert.Equal(System.Data.ConnectionState.Closed, connection.State);
    }
}

public sealed class GuardContext(DbContextOptions<GuardContext> options) : DbContext(options), IOutboxMigrationContext;
[DbContext(typeof(GuardContext))]
[Migration("202612100001_GuardFirst")]
public sealed class GuardFirst : Migration { protected override void Up(MigrationBuilder builder) { } protected override void Down(MigrationBuilder builder) { } }
[DbContext(typeof(GuardContext))]
[Migration("202612100002_GuardSecond")]
public sealed class GuardSecond : Migration { protected override void Up(MigrationBuilder builder) { } protected override void Down(MigrationBuilder builder) { } }
