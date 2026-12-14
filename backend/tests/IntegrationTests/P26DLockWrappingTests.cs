using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Hv.IntegrationTests;

public sealed class P26DLockWrappingTests
{
    private sealed class LockProbe { public int Id { get; set; } }
    private sealed class ProbeDb(DbContextOptions<ProbeDb> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<LockProbe>().ToTable("p26d_lock").HasKey(x => x.Id);
            modelBuilder.Entity<LockProbe>().Property(x => x.Id).HasColumnName("id");
        }
    }
    [Fact]
    public async Task Ef_wraps_postgres_lock_timeout_in_invalid_operation()
    {
        await using var pg = new PostgreSqlBuilder().WithImage("postgres:18.1")
            .WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c => { foreach (var ports in c.HostConfig.PortBindings.Values) foreach (var p in ports) p.HostIP = "127.0.0.1"; })
            .Build();
        await pg.StartAsync();
        await using var holder = new NpgsqlConnection(pg.GetConnectionString());
        await holder.OpenAsync();
        await using (var setup = new NpgsqlCommand("CREATE TABLE p26d_lock(id int primary key); INSERT INTO p26d_lock VALUES (1)", holder))
            await setup.ExecuteNonQueryAsync();
        await using var held = await holder.BeginTransactionAsync();
        await using (var lockRow = new NpgsqlCommand("SELECT id FROM p26d_lock WHERE id=1 FOR UPDATE", holder, held))
            await lockRow.ExecuteScalarAsync();
        var options = new DbContextOptionsBuilder<ProbeDb>().UseNpgsql(pg.GetConnectionString()).Options;
        await using var db = new ProbeDb(options);
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("SET LOCAL lock_timeout='100ms'");
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => db.Set<LockProbe>().FromSqlRaw("SELECT id FROM p26d_lock WHERE id=1 FOR UPDATE").SingleAsync());
        Assert.Equal("55P03", Assert.IsType<PostgresException>(error.InnerException).SqlState);
    }
}
