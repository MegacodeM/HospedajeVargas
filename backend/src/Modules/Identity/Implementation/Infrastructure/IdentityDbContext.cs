using System.Text.RegularExpressions;
using Hv.Identity.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Hv.Identity.Infrastructure;

public sealed partial class IdentityDbContext(DbContextOptions<IdentityDbContext> options)
    : IdentityDbContext<HvUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<UserSession> Sessions => Set<UserSession>();
    public DbSet<LoginThrottle> LoginThrottles => Set<LoginThrottle>();
    public DbSet<AdminGuard> AdminGuards => Set<AdminGuard>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema("identity");
        builder.Entity<HvUser>().ToTable("users", table =>
        {
            table.HasCheckConstraint("ck_users_name", "length(trim(name)) > 0");
            table.HasCheckConstraint("ck_users_versions", "role_version > 0 AND version > 0 AND access_failed_count >= 0");
        });
        builder.Entity<HvUser>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Entity<HvUser>().Property(x => x.Email).HasMaxLength(254).IsRequired();
        builder.Entity<HvUser>().Property(x => x.NormalizedEmail).IsRequired();
        builder.Entity<HvUser>().Property(x => x.UserName).IsRequired();
        builder.Entity<HvUser>().Property(x => x.NormalizedUserName).IsRequired();
        builder.Entity<HvUser>().Property(x => x.PasswordHash).IsRequired();
        builder.Entity<HvUser>().Property(x => x.SecurityStamp).IsRequired();
        builder.Entity<HvUser>().Property(x => x.ConcurrencyStamp).IsRequired();
        builder.Entity<HvUser>().HasIndex(x => x.NormalizedEmail).IsUnique();
        builder.Entity<IdentityRole<Guid>>().ToTable("roles", table =>
            table.HasCheckConstraint("ck_roles_name", "name IN ('ADMIN','RECEPTIONIST','HOUSEKEEPING','CUSTOMER') AND normalized_name=name"));
        builder.Entity<IdentityRole<Guid>>().Property(x => x.Name).IsRequired();
        builder.Entity<IdentityRole<Guid>>().Property(x => x.NormalizedName).IsRequired();
        builder.Entity<IdentityUserRole<Guid>>().ToTable("user_roles");
        builder.Entity<IdentityUserRole<Guid>>().HasIndex(x => x.UserId).IsUnique();
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("role_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");
        builder.Entity<UserSession>().ToTable("sessions", table =>
            table.HasCheckConstraint("ck_session_times", "last_seen_at >= created_at AND (revoked_at IS NULL OR revoked_at >= created_at) AND role_version > 0"));
        builder.Entity<UserSession>().HasKey(x => x.Id);
        builder.Entity<UserSession>().HasOne<HvUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<LoginThrottle>().ToTable("login_throttles", table =>
            table.HasCheckConstraint("ck_throttle", "octet_length(account_key)=32 AND failures>=0"));
        builder.Entity<LoginThrottle>().HasKey(x => x.AccountKey);
        builder.Entity<AdminGuard>().ToTable("admin_guard", table => table.HasCheckConstraint("ck_admin_guard", "id=1"));
        builder.Entity<AdminGuard>().HasKey(x => x.Id);
        builder.Entity<AdminGuard>().Property(x => x.Id).ValueGeneratedNever();
        builder.Entity<IdempotencyRecord>().ToTable("idempotency_records", table =>
            table.HasCheckConstraint("ck_idempotency", "octet_length(fingerprint)=32 AND result_schema_version > 0"));
        builder.Entity<IdempotencyRecord>().HasKey(x => new { x.ActorId, x.OperationId, x.Key });
        builder.Entity<IdempotencyRecord>().Property(x => x.OperationId).HasMaxLength(80);
        builder.Entity<IdempotencyRecord>().Property(x => x.ResultSnapshot).HasColumnType("jsonb");
        builder.Entity<IdempotencyRecord>().HasOne<HvUser>().WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.Restrict);
        foreach (var entity in builder.Model.GetEntityTypes())
        {
            foreach (var property in entity.GetProperties()) property.SetColumnName(SnakeCase(property.Name));
            foreach (var foreignKey in entity.GetForeignKeys()) foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }

    private static string SnakeCase(string value) => SnakeRegex().Replace(value, "$1_$2").ToLowerInvariant();
    [GeneratedRegex("([a-z0-9])([A-Z])", RegexOptions.CultureInvariant)]
    private static partial Regex SnakeRegex();
}
