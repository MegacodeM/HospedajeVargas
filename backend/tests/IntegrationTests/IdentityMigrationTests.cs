using Hv.Identity.Domain;
using Hv.Identity.Application;
using Hv.Identity.Infrastructure;
using Hv.Reporting.Infrastructure;
using Hv.Reporting.Contracts;
using Hv.BuildingBlocks.Time;
using Hv.BuildingBlocks.Transactions;
using Microsoft.Extensions.Logging.Abstractions;
using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Hv.IntegrationTests;

public class IdentityMigrationTests
{
    [Fact]
    public async Task Empty_database_migrates_identity_before_reporting_without_fake_tables()
    {
        await using var postgres = new PostgreSqlBuilder().WithImage("postgres:18.1")
            .WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(create =>
            {
                foreach (var bindings in create.HostConfig.PortBindings.Values)
                    foreach (var binding in bindings) binding.HostIP = "127.0.0.1";
            }).Build();
        await postgres.StartAsync();
        var connectionString = postgres.GetConnectionString();
        await using var connection = new NpgsqlConnection(connectionString);
        await using var identity = new IdentityDbContext(new DbContextOptionsBuilder<IdentityDbContext>()
            .UseNpgsql(connection, x => x.MigrationsHistoryTable("__identity_migrations", "identity")).Options);
        await using var reporting = new ReportingDbContext(new DbContextOptionsBuilder<ReportingDbContext>()
            .UseNpgsql(connection, x => x.MigrationsHistoryTable("__reporting_migrations", "reporting")).Options);
        await MigrateWithHostAsync(connectionString);
        await connection.OpenAsync();
        Assert.Equal(4L, await new NpgsqlCommand("SELECT count(*) FROM identity.roles", connection).ExecuteScalarAsync());
        Assert.Equal(11L, await new NpgsqlCommand("SELECT count(*) FROM information_schema.tables WHERE table_schema='identity' AND table_type='BASE TABLE' AND table_name<>'__identity_migrations'", connection).ExecuteScalarAsync());
        Assert.Equal(1L, await new NpgsqlCommand("SELECT count(*) FROM information_schema.table_constraints WHERE table_schema='reporting' AND table_name='audit_entries' AND constraint_type='FOREIGN KEY'", connection).ExecuteScalarAsync());
        Assert.Equal(4L, await new NpgsqlCommand("SELECT count(*) FROM information_schema.tables WHERE table_schema IN ('rooms','reservations','billing','website') AND table_name='outbox_events'", connection).ExecuteScalarAsync());
        var user = new HvUser { Id = Guid.NewGuid(), Name = "Usuario sintético", UserName = "user@example.test", NormalizedUserName = "USER@EXAMPLE.TEST", Email = "user@example.test", NormalizedEmail = "USER@EXAMPLE.TEST", CreatedAt = DateTimeOffset.UtcNow, SecurityStamp = Guid.NewGuid().ToString(), ConcurrencyStamp = Guid.NewGuid().ToString() };
        user.PasswordHash = new PasswordHasher<HvUser>().HashPassword(user, $"Hv-{Guid.NewGuid():N}Aa9!");
        identity.Users.Add(user);
        await identity.SaveChangesAsync();
        var audit = new AuditWriter(reporting, new SystemClock(TimeProvider.System), NullLogger<AuditWriter>.Instance);
        var auditFacts = new AuditFacts(user.Id, AuditRole.CUSTOMER, AuditAction.RESOURCE_CHANGED, null, Guid.NewGuid());
        await SharedUnitOfWork.ExecuteAsync(connection, [reporting], ct => audit.AppendSuccessAsync(auditFacts, ct));
        await using (var auditQuery = new NpgsqlCommand("SELECT count(*) FROM reporting.audit_entries WHERE actor_id=@id", connection))
        {
            auditQuery.Parameters.AddWithValue("id", user.Id);
            Assert.Equal(1L, await auditQuery.ExecuteScalarAsync());
        }
        await new NpgsqlCommand($"INSERT INTO identity.user_roles(user_id,role_id) VALUES ('{user.Id}','00000000-0000-4000-8000-000000000004')", connection).ExecuteNonQueryAsync();
        var duplicate = await Assert.ThrowsAsync<PostgresException>(() => new NpgsqlCommand($"INSERT INTO identity.user_roles(user_id,role_id) VALUES ('{user.Id}','00000000-0000-4000-8000-000000000003')", connection).ExecuteNonQueryAsync());
        Assert.Equal("23505", duplicate.SqlState);
        await using (var duplicateContext = new IdentityDbContext(new DbContextOptionsBuilder<IdentityDbContext>().UseNpgsql(connectionString).Options))
        {
            duplicateContext.Users.Add(new HvUser { Id = Guid.NewGuid(), Name = "Duplicado sintético", UserName = "otro@example.test", NormalizedUserName = "OTRO@EXAMPLE.TEST", Email = user.Email, NormalizedEmail = user.NormalizedEmail, CreatedAt = DateTimeOffset.UtcNow, SecurityStamp = Guid.NewGuid().ToString(), ConcurrencyStamp = Guid.NewGuid().ToString(), PasswordHash = user.PasswordHash });
            var emailError = await Assert.ThrowsAsync<DbUpdateException>(() => duplicateContext.SaveChangesAsync());
            Assert.Equal("23505", Assert.IsType<PostgresException>(emailError.InnerException).SqlState);
        }
        var session = new UserSession { Id = Guid.NewGuid(), UserId = user.Id, CreatedAt = DateTimeOffset.UtcNow, LastSeenAt = DateTimeOffset.UtcNow, RoleVersion = 1 };
        identity.Sessions.Add(session);
        await identity.SaveChangesAsync();
        var replicaOptions = new DbContextOptionsBuilder<IdentityDbContext>().UseNpgsql(connectionString).Options;
        await using var replicaA = new IdentityDbContext(replicaOptions);
        await using var replicaB = new IdentityDbContext(replicaOptions);
        var valid = await new SessionValidator(new AuthenticationStore(replicaA)).ValidateAndTouchAsync(user.Id, session.Id);
        Assert.NotNull(valid); Assert.Equal("CUSTOMER", valid.Role);
        var facade = new IdentityFacade(new AuthenticationStore(replicaA), new SessionValidator(new AuthenticationStore(replicaA)), null!, null!, null!, new UnavailableWorkerTaskQuery(), null!);
        Assert.Equal("CUSTOMER", (await facade.GetActiveUserAsync(user.Id))!.Role);
        Assert.Null(await facade.GetEligibleWorkerAsync(user.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => facade.LockAccountsAsync([user.Id]));
        await Assert.ThrowsAsync<InvalidOperationException>(() => facade.RevokeSessionsAsync(user.Id));
        await using (var locked = await replicaA.Database.BeginTransactionAsync())
        {
            await facade.LockAccountsAsync([user.Id]);
            await facade.RevokeSessionsAsync(user.Id);
            await locked.RollbackAsync();
        }
        Assert.NotNull(await new SessionValidator(new AuthenticationStore(replicaB)).ValidateAndTouchAsync(user.Id, session.Id));
        await using (var revoke = new NpgsqlCommand("UPDATE identity.sessions SET revoked_at=clock_timestamp() WHERE id=@id", connection))
        {
            revoke.Parameters.AddWithValue("id", session.Id);
            await revoke.ExecuteNonQueryAsync();
        }
        Assert.Null(await new SessionValidator(new AuthenticationStore(replicaB)).ValidateAndTouchAsync(user.Id, session.Id));

        // Segunda base vacía, provisionada con roles sin superusuario como en Compose.
        var migratorPassword = Guid.NewGuid().ToString("N");
        var runtimePassword = Guid.NewGuid().ToString("N");
        await new NpgsqlCommand($"CREATE ROLE hv_migrator LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE PASSWORD '{migratorPassword}'; CREATE ROLE hv_runtime LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE PASSWORD '{runtimePassword}'", connection).ExecuteNonQueryAsync();
        await new NpgsqlCommand("CREATE DATABASE hv_least_privilege", connection).ExecuteNonQueryAsync();
        await new NpgsqlCommand("GRANT CREATE ON DATABASE hv_least_privilege TO hv_migrator", connection).ExecuteNonQueryAsync();
        var adminBuilder = new NpgsqlConnectionStringBuilder(connectionString) { Database = "hv_least_privilege" };
        await using var provision = new NpgsqlConnection(adminBuilder.ConnectionString);
        await provision.OpenAsync();
        await new NpgsqlCommand("CREATE SCHEMA identity AUTHORIZATION hv_migrator; CREATE SCHEMA rooms AUTHORIZATION hv_migrator; CREATE SCHEMA reservations AUTHORIZATION hv_migrator; CREATE SCHEMA billing AUTHORIZATION hv_migrator; CREATE SCHEMA notifications AUTHORIZATION hv_migrator; CREATE SCHEMA reporting AUTHORIZATION hv_migrator; CREATE SCHEMA website AUTHORIZATION hv_migrator; GRANT USAGE ON SCHEMA identity, rooms, reservations, billing, notifications, reporting, website TO hv_runtime;", provision).ExecuteNonQueryAsync();
        var leastPrivilege = new NpgsqlConnectionStringBuilder(adminBuilder.ConnectionString) { Username = "hv_migrator", Password = migratorPassword };
        await MigrateWithHostAsync(leastPrivilege.ConnectionString);
        var runtimeBuilder = new NpgsqlConnectionStringBuilder(adminBuilder.ConnectionString) { Username = "hv_runtime", Password = runtimePassword };
        await using (var reportSource=NpgsqlDataSource.Create(runtimeBuilder.ConnectionString))
        {
            var reports=new HospedajeVargas.Api.Orchestration.ReportingCoordinator(reportSource,new Hv.Rooms.Infrastructure.RoomReportingFacts(),new Hv.Reservations.Infrastructure.ReservationReportingFacts(),new Hv.Billing.Infrastructure.CashReportingFactsReader());
            var emptyReport=await reports.OccupancyAsync(new DateOnly(2025,1,1),new DateOnly(2025,1,2),default);
            Assert.Null(emptyReport!.Percentage);
        }
        Assert.Equal(true, await new NpgsqlCommand("SELECT has_table_privilege('hv_runtime','identity.users','INSERT') AND NOT has_table_privilege('hv_runtime','identity.users','DELETE') AND has_table_privilege('hv_runtime','reporting.audit_entries','INSERT') AND NOT has_table_privilege('hv_runtime','reporting.audit_entries','UPDATE')", provision).ExecuteScalarAsync());
        Assert.Equal(false, await new NpgsqlCommand("SELECT has_database_privilege('hv_runtime','hv_least_privilege','CREATE')", provision).ExecuteScalarAsync());
        Assert.Null(await new SessionValidator(new AuthenticationStore(replicaA)).ValidateAndTouchAsync(user.Id, session.Id));
        await using (var expireIdle = new NpgsqlCommand("UPDATE identity.sessions SET revoked_at=NULL, created_at=clock_timestamp()-interval '2 hours', last_seen_at=clock_timestamp()-interval '31 minutes' WHERE id=@id", connection))
        {
            expireIdle.Parameters.AddWithValue("id", session.Id); await expireIdle.ExecuteNonQueryAsync();
        }
        Assert.Null(await new SessionValidator(new AuthenticationStore(replicaB)).ValidateAndTouchAsync(user.Id, session.Id));
        await using (var expireAbsolute = new NpgsqlCommand("UPDATE identity.sessions SET created_at=clock_timestamp()-interval '9 hours', last_seen_at=clock_timestamp() WHERE id=@id", connection))
        {
            expireAbsolute.Parameters.AddWithValue("id", session.Id); await expireAbsolute.ExecuteNonQueryAsync();
        }
        Assert.Null(await new SessionValidator(new AuthenticationStore(replicaB)).ValidateAndTouchAsync(user.Id, session.Id));
        await using (var changeVersion = new NpgsqlCommand("UPDATE identity.sessions SET created_at=clock_timestamp(), last_seen_at=clock_timestamp() WHERE id=@session; UPDATE identity.users SET role_version=role_version+1 WHERE id=@user", connection))
        {
            changeVersion.Parameters.AddWithValue("session", session.Id); changeVersion.Parameters.AddWithValue("user", user.Id);
            await changeVersion.ExecuteNonQueryAsync();
        }
        Assert.Null(await new SessionValidator(new AuthenticationStore(replicaB)).ValidateAndTouchAsync(user.Id, session.Id));
    }

    internal static async Task MigrateWithHostAsync(string connectionString)
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "HospedajeVargas.sln"))) root = root.Parent;
        Assert.NotNull(root);
        var dll = Path.Combine(root!.FullName, "src", "HospedajeVargas.Api", "bin", "Debug", "net10.0", "HospedajeVargas.Api.dll");
        var start = new ProcessStartInfo("dotnet") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
        start.ArgumentList.Add(dll); start.ArgumentList.Add("--migrate");
        start.Environment["ConnectionStrings__Migrator"] = connectionString;
        using var process = Process.Start(start) ?? throw new InvalidOperationException("No se pudo iniciar el migrador aislado.");
        try
        {
            var output = process.StandardOutput.ReadToEndAsync();
            var errors = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(30));
            await Task.WhenAll(output, errors);
            if (process.ExitCode != 0)
            {
                var combined = await output + await errors;
                var code = System.Text.RegularExpressions.Regex.Match(combined, @"\b(?:42501|42P01|3F000|23505|23503)\b").Value;
                var permission = System.Text.RegularExpressions.Regex.Match(combined, @"permission denied for (?:database|schema|relation) [A-Za-z0-9_]+").Value;
                throw new InvalidOperationException($"El migrador aislado falló. SQLSTATE: {code}; {permission}");
            }
        }
        finally
        {
            if (!process.HasExited) { process.Kill(entireProcessTree: true); await process.WaitForExitAsync(); }
        }
    }
}
