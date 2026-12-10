using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Hv.Website.Infrastructure.Outbox;
[DbContext(typeof(WebsiteOutboxDbContext))]
[Migration("202612100003_WebsiteOutbox")]
public sealed class InitialOutbox : Migration
{
    protected override void Up(MigrationBuilder builder) => builder.Sql("""
        CREATE SCHEMA IF NOT EXISTS website;
        CREATE TABLE website.outbox_events (
         id uuid PRIMARY KEY, type varchar(80) NOT NULL, schema_version integer NOT NULL CHECK(schema_version>0),
         occurred_at timestamptz NOT NULL, resource_id uuid NOT NULL, correlation_id varchar(100) NOT NULL,
         payload jsonb NOT NULL CHECK(jsonb_typeof(payload)='object'), recipient_ids uuid[] NOT NULL DEFAULT ARRAY[]::uuid[]);
        CREATE TABLE website.outbox_deliveries (
         event_id uuid NOT NULL REFERENCES website.outbox_events(id) ON DELETE RESTRICT,
         consumer varchar(60) NOT NULL CHECK(consumer IN ('Notifications','CacheInvalidation')),
         state varchar(30) NOT NULL CHECK(state IN ('PENDING','LEASED','DELIVERED','FAILED_REQUIRES_REVIEW')),
         attempts integer NOT NULL CHECK(attempts>=0), next_attempt_at timestamptz NOT NULL,
         lease_owner varchar(100), lease_token uuid, lease_until timestamptz, last_error_code varchar(80), delivered_at timestamptz, PRIMARY KEY(event_id,consumer),
         CHECK((state='LEASED' AND lease_owner IS NOT NULL AND lease_token IS NOT NULL AND lease_until IS NOT NULL) OR (state<>'LEASED' AND lease_owner IS NULL AND lease_token IS NULL AND lease_until IS NULL)),
         CHECK((state='DELIVERED') = (delivered_at IS NOT NULL)));
        CREATE INDEX ix_outbox_claim ON website.outbox_deliveries(consumer,state,next_attempt_at);
        DO $$ BEGIN IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname='hv_runtime') THEN
         GRANT SELECT,INSERT ON website.outbox_events TO hv_runtime;
         GRANT SELECT,INSERT,UPDATE ON website.outbox_deliveries TO hv_runtime;
        END IF; END $$;
        CREATE TABLE website.projection_versions(name varchar(40) PRIMARY KEY, version bigint NOT NULL CHECK(version > 0));
        INSERT INTO website.projection_versions(name,version) VALUES ('website',1),('services',1),('gallery',1);
        DO $$ BEGIN IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname='hv_runtime') THEN GRANT SELECT,UPDATE ON website.projection_versions TO hv_runtime; END IF; END $$;
        """);
    protected override void Down(MigrationBuilder builder) => throw new NotSupportedException("No se elimina Outbox automáticamente.");
}
