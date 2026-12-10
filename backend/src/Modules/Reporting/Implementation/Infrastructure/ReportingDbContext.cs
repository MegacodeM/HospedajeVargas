using Hv.Reporting.Domain;
using Microsoft.EntityFrameworkCore;

namespace Hv.Reporting.Infrastructure;

public sealed class ReportingDbContext(DbContextOptions<ReportingDbContext> options) : DbContext(options)
{
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
    protected override void OnModelCreating(ModelBuilder builder)
    {
        var entity = builder.Entity<AuditEntry>();
        entity.ToTable("audit_entries", "reporting");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id");
        entity.Property(x => x.ActorId).HasColumnName("actor_id");
        entity.Property(x => x.Role).HasColumnName("role").HasMaxLength(20);
        entity.Property(x => x.Action).HasColumnName("action").HasMaxLength(80);
        entity.Property(x => x.ResourceId).HasColumnName("resource_id");
        entity.Property(x => x.At).HasColumnName("at");
        entity.Property(x => x.Outcome).HasColumnName("outcome").HasMaxLength(30);
        entity.Property(x => x.CorrelationId).HasColumnName("correlation_id").HasMaxLength(100);
        // Reservado en el diccionario; el escritor T03 no recibe ni guarda datos arbitrarios.
        entity.Property<string>("ChangeSummary").HasColumnName("change_summary").HasColumnType("jsonb");
    }
}
