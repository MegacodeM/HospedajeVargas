using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Hv.Website.Infrastructure;

public sealed class ContentDb(DbContextOptions<ContentDb> options) : DbContext(options);
[DbContext(typeof(ContentDb))]
[Migration("20261211000200_WebsiteContent")]
public sealed class WebsiteContent : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        CREATE TABLE website.media(id uuid PRIMARY KEY,storage_key varchar(255) NOT NULL UNIQUE,
          content_type varchar(32) NOT NULL CHECK(content_type IN ('image/jpeg','image/png','image/webp')),
          width int NOT NULL CHECK(width>0),height int NOT NULL CHECK(height>0),byte_size bigint NOT NULL CHECK(byte_size>0),
          sha256 bytea NOT NULL CHECK(octet_length(sha256)=32),created_at timestamptz NOT NULL DEFAULT clock_timestamp());
        CREATE TABLE website.site_settings(id uuid PRIMARY KEY,singleton boolean NOT NULL UNIQUE DEFAULT true CHECK(singleton),
          name varchar(120) NOT NULL,title varchar(160) NOT NULL,description varchar(2000) NOT NULL,
          cover_id uuid REFERENCES website.media ON DELETE RESTRICT,demo boolean NOT NULL DEFAULT true,version bigint NOT NULL DEFAULT 1 CHECK(version>0));
        CREATE TABLE website.services(id uuid PRIMARY KEY,name varchar(120) NOT NULL CHECK(trim(name)<>''),description varchar(2000) NOT NULL,
          published boolean NOT NULL DEFAULT false,version bigint NOT NULL DEFAULT 1 CHECK(version>0));
        CREATE TABLE website.contact_info(id smallint PRIMARY KEY CHECK(id=1),email varchar(254),phone varchar(30),location_text varchar(300) NOT NULL,
          version bigint NOT NULL DEFAULT 1 CHECK(version>0));
        CREATE TABLE website.policies(version varchar(60) PRIMARY KEY,check_in_from time(0) NOT NULL,check_out_by time(0) NOT NULL,
          hold_minutes smallint NOT NULL CHECK(hold_minutes>0),cancellation_rule varchar(40) NOT NULL CHECK(cancellation_rule='BEFORE_CHECK_IN_TIME'),
          active boolean NOT NULL,created_at timestamptz NOT NULL DEFAULT clock_timestamp());
        CREATE UNIQUE INDEX ix_policy_active ON website.policies(active) WHERE active;
        CREATE FUNCTION website.guard_policy_version() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
          IF TG_OP='DELETE' OR (to_jsonb(OLD)-'active') IS DISTINCT FROM (to_jsonb(NEW)-'active') THEN
            RAISE EXCEPTION 'Create a new executable policy version';
          END IF;
          RETURN NEW;
        END $$;
        CREATE TRIGGER guard_policy_version BEFORE UPDATE OR DELETE ON website.policies FOR EACH ROW EXECUTE FUNCTION website.guard_policy_version();
        CREATE TABLE website.policy_texts(policy_version varchar(60) NOT NULL REFERENCES website.policies ON DELETE RESTRICT,
          revision bigint NOT NULL CHECK(revision>0),display_text varchar(4000) NOT NULL CHECK(trim(display_text)<>''),
          operational_text varchar(1000) NOT NULL CHECK(trim(operational_text)<>''),
          created_at timestamptz NOT NULL DEFAULT clock_timestamp(),created_by uuid REFERENCES identity.users ON DELETE RESTRICT,
          PRIMARY KEY(policy_version,revision));
        CREATE FUNCTION website.immutable_text() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
          RAISE EXCEPTION 'Immutable policy revision'; END $$;
        CREATE TRIGGER immutable_policy_revision BEFORE UPDATE OR DELETE ON website.policy_texts FOR EACH ROW EXECUTE FUNCTION website.immutable_text();
        INSERT INTO website.site_settings(id,name,title,description) VALUES(gen_random_uuid(),'Hospedaje Vargas','Hospedaje Vargas','Prototipo académico');
        INSERT INTO website.contact_info(id,email,location_text) VALUES(1,'contacto@example.test','Caso académico');
        DO $$ BEGIN IF EXISTS (SELECT FROM pg_roles WHERE rolname='hv_runtime') THEN
          GRANT SELECT,UPDATE ON website.site_settings,website.contact_info TO hv_runtime;
          GRANT SELECT,INSERT,UPDATE ON website.services TO hv_runtime;
          GRANT SELECT,INSERT ON website.media,website.policy_texts TO hv_runtime;
          GRANT SELECT ON website.policies TO hv_runtime;
        END IF; END $$;
        """);
    protected override void Down(MigrationBuilder m) => throw new NotSupportedException("Las revisiones deben conservarse.");
}
