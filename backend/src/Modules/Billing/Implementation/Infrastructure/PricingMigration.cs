using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hv.Billing.Infrastructure;
public sealed class PricingDb(DbContextOptions<PricingDb> options) : DbContext(options);
[DbContext(typeof(PricingDb))]
[Migration("20261211000300_BillingPricing")]
public sealed class BillingPricing : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        CREATE EXTENSION IF NOT EXISTS btree_gist;
        CREATE TABLE billing.base_rates(id uuid PRIMARY KEY,type_id uuid NOT NULL REFERENCES rooms.room_types(id) ON DELETE RESTRICT,
          amount numeric(12,2) NOT NULL CHECK(amount>0 AND amount<=999999.99),effective_at timestamptz NOT NULL DEFAULT clock_timestamp(),
          retired_at timestamptz CHECK(retired_at>=effective_at),version bigint NOT NULL CHECK(version>0),UNIQUE(type_id,version));
        CREATE UNIQUE INDEX ux_base_current ON billing.base_rates(type_id) WHERE retired_at IS NULL;
        CREATE TABLE billing.festive_rates(id uuid PRIMARY KEY,series_id uuid NOT NULL,type_id uuid NOT NULL REFERENCES rooms.room_types(id) ON DELETE RESTRICT,
          period daterange NOT NULL CHECK(NOT isempty(period) AND lower_inc(period) AND NOT upper_inc(period) AND NOT lower_inf(period) AND NOT upper_inf(period)),
          amount numeric(12,2) NOT NULL CHECK(amount>0 AND amount<=999999.99),active boolean NOT NULL,
          version bigint NOT NULL CHECK(version>0),effective_at timestamptz NOT NULL DEFAULT clock_timestamp(),
          retired_at timestamptz CHECK(retired_at>=effective_at),CHECK(NOT active OR retired_at IS NULL),UNIQUE(series_id,version));
        CREATE UNIQUE INDEX ux_festive_current ON billing.festive_rates(series_id) WHERE retired_at IS NULL;
        ALTER TABLE billing.festive_rates ADD CONSTRAINT ex_festive_overlap EXCLUDE USING gist(type_id WITH =,period WITH &&) WHERE (active AND retired_at IS NULL);
        CREATE FUNCTION billing.guard_base_revision() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
          IF TG_OP='DELETE' OR OLD.retired_at IS NOT NULL OR NEW.retired_at IS NULL OR (to_jsonb(OLD)-'retired_at') IS DISTINCT FROM (to_jsonb(NEW)-'retired_at') THEN RAISE EXCEPTION 'immutable rate'; END IF; RETURN NEW; END $$;
        CREATE TRIGGER guard_base_revision BEFORE UPDATE OR DELETE ON billing.base_rates FOR EACH ROW EXECUTE FUNCTION billing.guard_base_revision();
        CREATE FUNCTION billing.guard_festive_revision() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
          IF TG_OP='DELETE' OR OLD.retired_at IS NOT NULL OR NEW.retired_at IS NULL OR NEW.active OR (to_jsonb(OLD)-'retired_at'-'active') IS DISTINCT FROM (to_jsonb(NEW)-'retired_at'-'active') THEN RAISE EXCEPTION 'immutable rate'; END IF; RETURN NEW; END $$;
        CREATE TRIGGER guard_festive_revision BEFORE UPDATE OR DELETE ON billing.festive_rates FOR EACH ROW EXECUTE FUNCTION billing.guard_festive_revision();
        DO $$ BEGIN IF EXISTS (SELECT FROM pg_roles WHERE rolname='hv_runtime') THEN
          GRANT SELECT,INSERT,UPDATE ON billing.base_rates,billing.festive_rates TO hv_runtime;
        END IF; END $$;
        """);
    protected override void Down(MigrationBuilder m) => throw new NotSupportedException("El historial debe conservarse.");
}
