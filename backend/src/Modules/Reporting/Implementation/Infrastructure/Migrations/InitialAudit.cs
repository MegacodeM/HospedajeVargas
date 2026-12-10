using Hv.Reporting.Infrastructure;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hv.Reporting.Infrastructure.Migrations;

[DbContext(typeof(ReportingDbContext))]
[Migration("202612100002_InitialAudit")]
public sealed class InitialAudit : Migration
{
    protected override void Up(MigrationBuilder builder) => builder.Sql("""
        CREATE SCHEMA IF NOT EXISTS reporting;
        CREATE TABLE reporting.audit_entries (
          id uuid PRIMARY KEY, actor_id uuid NULL REFERENCES identity.users(id) ON DELETE RESTRICT,
          role varchar(20) NOT NULL CHECK (role IN ('ADMIN','RECEPTIONIST','HOUSEKEEPING','CUSTOMER','SYSTEM','ANONYMOUS')),
          action varchar(80) NOT NULL, resource_id uuid NULL, at timestamptz NOT NULL,
          outcome varchar(30) NOT NULL CHECK (outcome IN ('SUCCESS','REJECTED','FAILURE')),
          correlation_id varchar(100) NOT NULL,
          change_summary jsonb NULL CHECK (change_summary IS NULL OR jsonb_typeof(change_summary) = 'object')
        );
        REVOKE ALL ON reporting.audit_entries FROM PUBLIC;
        DO $$ BEGIN
          IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'hv_runtime') THEN
            GRANT SELECT, INSERT ON reporting.audit_entries TO hv_runtime;
          END IF;
        END $$;
        """);

    protected override void Down(MigrationBuilder builder) =>
        throw new NotSupportedException("No se admite eliminación automática del historial de auditoría.");
}
