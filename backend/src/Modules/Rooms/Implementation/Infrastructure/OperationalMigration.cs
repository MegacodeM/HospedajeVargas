using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hv.Rooms.Infrastructure;

[DbContext(typeof(InventoryDb))]
[Migration("20261212001100_OperationalBlocks")]
public sealed class OperationalBlocks : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        CREATE TABLE rooms.operational_blocks (
          id uuid PRIMARY KEY, room_id uuid NOT NULL REFERENCES rooms.rooms(id) ON DELETE RESTRICT,
          kind varchar(15) NOT NULL CHECK(kind IN ('PLANIFICADO','CRITICO')),
          start_date date NOT NULL, end_date date, created_at timestamptz NOT NULL,
          created_by uuid NOT NULL REFERENCES identity.users(id) ON DELETE RESTRICT,
          reason varchar(500) NOT NULL CHECK(length(trim(reason)) BETWEEN 1 AND 500),
          closed_at timestamptz, closed_by uuid REFERENCES identity.users(id) ON DELETE RESTRICT,
          close_reason varchar(500), version bigint NOT NULL CHECK(version>0), UNIQUE(id,room_id),
          CHECK((kind='PLANIFICADO' AND end_date IS NOT NULL AND end_date>start_date) OR (kind='CRITICO' AND end_date IS NULL)),
          CHECK((closed_at IS NULL AND closed_by IS NULL AND close_reason IS NULL) OR
                (closed_at IS NOT NULL AND closed_by IS NOT NULL AND close_reason IS NOT NULL AND length(trim(close_reason)) BETWEEN 1 AND 500 AND closed_at>=created_at)));
        CREATE INDEX ix_operational_blocks_room ON rooms.operational_blocks(room_id,start_date,end_date) WHERE closed_at IS NULL;
        CREATE TABLE rooms.incidents (
          id uuid PRIMARY KEY, room_id uuid NOT NULL REFERENCES rooms.rooms(id) ON DELETE RESTRICT,
          task_id uuid, severity varchar(10) NOT NULL CHECK(severity IN ('NORMAL','CRITICA')),
          description varchar(500) NOT NULL CHECK(length(trim(description)) BETWEEN 1 AND 500),
          status varchar(10) NOT NULL CHECK(status IN ('ABIERTA','RESUELTA')),
          created_at timestamptz NOT NULL, created_by uuid NOT NULL REFERENCES identity.users(id) ON DELETE RESTRICT,
          block_id uuid UNIQUE REFERENCES rooms.operational_blocks(id) ON DELETE RESTRICT,
          resolved_at timestamptz, resolved_by uuid REFERENCES identity.users(id) ON DELETE RESTRICT,
          resolve_reason varchar(500), version bigint NOT NULL CHECK(version>0), UNIQUE(id,room_id),
          FOREIGN KEY(block_id,room_id) REFERENCES rooms.operational_blocks(id,room_id) ON DELETE RESTRICT,
          CHECK((severity='CRITICA')=(block_id IS NOT NULL)),
          CHECK((status='ABIERTA' AND resolved_at IS NULL AND resolved_by IS NULL AND resolve_reason IS NULL) OR
                (status='RESUELTA' AND resolved_at IS NOT NULL AND resolved_by IS NOT NULL AND resolve_reason IS NOT NULL AND length(trim(resolve_reason)) BETWEEN 1 AND 500 AND resolved_at>=created_at)));
        CREATE INDEX ix_incidents_room ON rooms.incidents(room_id,status,created_at,id);
        CREATE FUNCTION rooms.guard_incident_insert() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
          IF NEW.status<>'ABIERTA' OR NEW.version<>1 OR
             (NEW.severity='CRITICA' AND NOT EXISTS(SELECT FROM rooms.operational_blocks WHERE id=NEW.block_id AND room_id=NEW.room_id AND kind='CRITICO' AND closed_at IS NULL))
          THEN RAISE EXCEPTION 'invalid incident creation'; END IF; RETURN NEW; END $$;
        CREATE TRIGGER guard_incident_insert BEFORE INSERT ON rooms.incidents FOR EACH ROW EXECUTE FUNCTION rooms.guard_incident_insert();
        CREATE TABLE rooms.operational_history (
          id uuid PRIMARY KEY, room_id uuid NOT NULL REFERENCES rooms.rooms(id) ON DELETE RESTRICT,
          resource_id uuid NOT NULL, action varchar(20) NOT NULL, actor_id uuid NOT NULL REFERENCES identity.users(id) ON DELETE RESTRICT,
          at timestamptz NOT NULL, reason varchar(500));
        CREATE FUNCTION rooms.guard_operational_block() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
          IF TG_OP='DELETE' OR OLD.closed_at IS NOT NULL THEN RAISE EXCEPTION 'operational block history is retained'; END IF;
          IF NEW.closed_at IS NULL OR NEW.version<>OLD.version+1 OR
             (to_jsonb(NEW)-'closed_at'-'closed_by'-'close_reason'-'version') IS DISTINCT FROM
             (to_jsonb(OLD)-'closed_at'-'closed_by'-'close_reason'-'version') THEN RAISE EXCEPTION 'invalid operational block update'; END IF;
          RETURN NEW; END $$;
        CREATE TRIGGER guard_operational_block BEFORE UPDATE OR DELETE ON rooms.operational_blocks FOR EACH ROW EXECUTE FUNCTION rooms.guard_operational_block();
        CREATE FUNCTION rooms.guard_incident() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
          IF TG_OP='DELETE' OR OLD.status<>'ABIERTA' OR NEW.status<>'RESUELTA' OR NEW.version<>OLD.version+1 OR
             (to_jsonb(NEW)-'status'-'resolved_at'-'resolved_by'-'resolve_reason'-'version') IS DISTINCT FROM
             (to_jsonb(OLD)-'status'-'resolved_at'-'resolved_by'-'resolve_reason'-'version') THEN RAISE EXCEPTION 'invalid incident update'; END IF;
          RETURN NEW; END $$;
        CREATE TRIGGER guard_incident BEFORE UPDATE OR DELETE ON rooms.incidents FOR EACH ROW EXECUTE FUNCTION rooms.guard_incident();
        CREATE FUNCTION rooms.guard_operational_history() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'operational history is retained'; END $$;
        CREATE TRIGGER guard_operational_history BEFORE UPDATE OR DELETE ON rooms.operational_history FOR EACH ROW EXECUTE FUNCTION rooms.guard_operational_history();
        DO $$ BEGIN IF EXISTS (SELECT FROM pg_roles WHERE rolname='hv_runtime') THEN
          GRANT SELECT,INSERT,UPDATE ON rooms.operational_blocks,rooms.incidents TO hv_runtime;
          GRANT SELECT,INSERT ON rooms.operational_history TO hv_runtime;
        END IF; END $$;
        """);
    protected override void Down(MigrationBuilder m) => throw new NotSupportedException("El historial operativo debe conservarse.");
}
