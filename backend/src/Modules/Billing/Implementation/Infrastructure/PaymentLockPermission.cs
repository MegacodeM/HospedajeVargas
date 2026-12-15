using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hv.Billing.Infrastructure;

[DbContext(typeof(PaymentDb))]
[Migration("20261213000100_PaymentLockPermission")]
public sealed class PaymentLockPermission : Migration
{
    protected override void Up(MigrationBuilder migration) => migration.Sql("""
        DO $$ BEGIN IF EXISTS (SELECT FROM pg_roles WHERE rolname = 'hv_runtime') THEN
          GRANT UPDATE (id) ON billing.payment_attempts TO hv_runtime;
        END IF; END $$;
        """);

    protected override void Down(MigrationBuilder migration) => migration.Sql("""
        DO $$ BEGIN IF EXISTS (SELECT FROM pg_roles WHERE rolname = 'hv_runtime') THEN
          REVOKE UPDATE (id) ON billing.payment_attempts FROM hv_runtime;
        END IF; END $$;
        """);
}
