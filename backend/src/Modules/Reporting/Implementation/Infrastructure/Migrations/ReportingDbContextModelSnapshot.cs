using Hv.Reporting.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

namespace Hv.Reporting.Infrastructure.Migrations;

[DbContext(typeof(ReportingDbContext))]
public sealed class ReportingDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "10.0.0").HasAnnotation("Relational:MaxIdentifierLength", 63);
        modelBuilder.HasAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);
        modelBuilder.Entity<AuditEntry>(entity =>
        {
            entity.Property(x => x.Id).ValueGeneratedOnAdd().HasColumnType("uuid").HasColumnName("id");
            entity.Property(x => x.ActorId).HasColumnType("uuid").HasColumnName("actor_id");
            entity.Property(x => x.Role).IsRequired().HasMaxLength(20).HasColumnType("character varying(20)").HasColumnName("role");
            entity.Property(x => x.Action).IsRequired().HasMaxLength(80).HasColumnType("character varying(80)").HasColumnName("action");
            entity.Property(x => x.ResourceId).HasColumnType("uuid").HasColumnName("resource_id");
            entity.Property(x => x.At).HasColumnType("timestamp with time zone").HasColumnName("at");
            entity.Property(x => x.Outcome).IsRequired().HasMaxLength(30).HasColumnType("character varying(30)").HasColumnName("outcome");
            entity.Property(x => x.CorrelationId).IsRequired().HasMaxLength(100).HasColumnType("character varying(100)").HasColumnName("correlation_id");
            entity.Property<string>("ChangeSummary").HasColumnType("jsonb").HasColumnName("change_summary");
            entity.HasKey(x => x.Id);
            entity.ToTable("audit_entries", "reporting");
        });
    }
}
