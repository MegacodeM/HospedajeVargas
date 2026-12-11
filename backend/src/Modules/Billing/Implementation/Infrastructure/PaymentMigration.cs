using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hv.Billing.Infrastructure;

public sealed class PaymentDb(DbContextOptions<PaymentDb> options) : DbContext(options);

[DbContext(typeof(PaymentDb))]
[Migration("20261211000600_SimulatedPayments")]
public sealed class SimulatedPayments : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        CREATE TABLE billing.payment_attempts (
          id uuid PRIMARY KEY,
          reservation_id uuid NOT NULL,
          amount numeric(12,2) NOT NULL CHECK (amount>0),
          currency char(3) NOT NULL CHECK (currency='PEN'),
          status varchar(10) NOT NULL CHECK (status IN ('APROBADO','RECHAZADO')),
          scenario varchar(20) NOT NULL CHECK (scenario IN ('STANDARD_DEMO','DECLINE_DEMO')),
          recorded_at timestamptz NOT NULL,
          recorded_by uuid NOT NULL REFERENCES identity.users(id) ON DELETE RESTRICT,
          FOREIGN KEY (reservation_id,amount,currency) REFERENCES reservations.reservations(id,total,currency) ON DELETE RESTRICT,
          UNIQUE (id,reservation_id,amount,currency,status)
        );
        CREATE UNIQUE INDEX ux_payment_approved ON billing.payment_attempts(reservation_id) WHERE status='APROBADO';
        CREATE INDEX ix_payment_reservation ON billing.payment_attempts(reservation_id,recorded_at,id);
        CREATE INDEX ix_payment_approved_date ON billing.payment_attempts(recorded_at,reservation_id) WHERE status='APROBADO';
        CREATE FUNCTION billing.guard_payment_history() RETURNS trigger LANGUAGE plpgsql AS $$
        BEGIN RAISE EXCEPTION 'payment history is immutable'; END $$;
        CREATE TRIGGER immutable_payment_history BEFORE UPDATE OR DELETE ON billing.payment_attempts
          FOR EACH ROW EXECUTE FUNCTION billing.guard_payment_history();
        DO $$ BEGIN IF EXISTS (SELECT FROM pg_roles WHERE rolname='hv_runtime') THEN
          GRANT SELECT,INSERT ON billing.payment_attempts TO hv_runtime;
        END IF; END $$;
        """);
    protected override void Down(MigrationBuilder m) => throw new NotSupportedException("El historial de pagos debe conservarse.");
}
