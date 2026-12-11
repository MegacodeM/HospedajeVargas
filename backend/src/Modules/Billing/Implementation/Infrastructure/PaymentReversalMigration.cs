using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Hv.Billing.Infrastructure;

[DbContext(typeof(PaymentDb))]
[Migration("20261211000700_PaymentReversals")]
public sealed class PaymentReversals : Migration
{
    protected override void Up(MigrationBuilder m)=>m.Sql("""
        CREATE TABLE billing.payment_reversals(
          id uuid PRIMARY KEY,payment_id uuid NOT NULL UNIQUE,reservation_id uuid NOT NULL UNIQUE,
          amount numeric(12,2) NOT NULL CHECK(amount>0),currency char(3) NOT NULL CHECK(currency='PEN'),
          payment_status varchar(10) NOT NULL DEFAULT 'APROBADO' CHECK(payment_status='APROBADO'),
          recorded_at timestamptz NOT NULL,reason_code varchar(60) NOT NULL,recorded_by uuid NOT NULL REFERENCES identity.users(id) ON DELETE RESTRICT,
          FOREIGN KEY(payment_id,reservation_id,amount,currency,payment_status)
            REFERENCES billing.payment_attempts(id,reservation_id,amount,currency,status) ON DELETE RESTRICT);
        CREATE INDEX ix_reversal_recorded_at ON billing.payment_reversals(recorded_at,reservation_id);
        CREATE TRIGGER immutable_reversal_history BEFORE UPDATE OR DELETE ON billing.payment_reversals
          FOR EACH ROW EXECUTE FUNCTION billing.guard_payment_history();
        DO $$ BEGIN IF EXISTS (SELECT FROM pg_roles WHERE rolname='hv_runtime') THEN
          GRANT SELECT,INSERT ON billing.payment_reversals TO hv_runtime;
        END IF; END $$;
        """);
    protected override void Down(MigrationBuilder m)=>throw new NotSupportedException("El historial de reversiones debe conservarse.");
}
