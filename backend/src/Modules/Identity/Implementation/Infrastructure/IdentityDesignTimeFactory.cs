using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Hv.Identity.Infrastructure;

public sealed class IdentityDesignTimeFactory : IDesignTimeDbContextFactory<IdentityDbContext>
{
    public IdentityDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("HV_IDENTITY_DESIGN_CONNECTION")
            ?? throw new InvalidOperationException("Se requiere HV_IDENTITY_DESIGN_CONNECTION para herramientas EF.");
        return new IdentityDbContext(new DbContextOptionsBuilder<IdentityDbContext>()
            .UseNpgsql(connection, options => options.MigrationsHistoryTable("__identity_migrations", "identity"))
            .Options);
    }
}
