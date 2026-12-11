using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hv.Reservations.Infrastructure;

[DbContext(typeof(ReservationDb))]
[Migration("20261212000800_Stays")]
public sealed class Stays : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        CREATE TABLE reservations.stays (
          id uuid PRIMARY KEY, reservation_id uuid NOT NULL UNIQUE, room_id uuid NOT NULL,
          checked_in_at timestamptz NOT NULL, checked_in_by uuid NOT NULL REFERENCES identity.users(id) ON DELETE RESTRICT,
          checked_out_at timestamptz, checked_out_by uuid REFERENCES identity.users(id) ON DELETE RESTRICT,
          FOREIGN KEY(reservation_id,room_id) REFERENCES reservations.reservations(id,room_id) ON DELETE RESTRICT,
          UNIQUE(id,room_id),
          CHECK((checked_out_at IS NULL) = (checked_out_by IS NULL)),
          CHECK(checked_out_at IS NULL OR checked_out_at>=checked_in_at));
        CREATE UNIQUE INDEX ux_open_stay_room ON reservations.stays(room_id) WHERE checked_out_at IS NULL;
        CREATE FUNCTION reservations.guard_stay() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
          IF TG_OP='DELETE' THEN RAISE EXCEPTION 'stay history is retained'; END IF;
          IF TG_OP='INSERT' THEN
            IF NEW.checked_out_at IS NOT NULL THEN RAISE EXCEPTION 'stay must start open'; END IF;
          ELSIF OLD.checked_out_at IS NOT NULL OR NEW.checked_out_at IS NULL OR
            (to_jsonb(OLD)-'checked_out_at'-'checked_out_by') IS DISTINCT FROM (to_jsonb(NEW)-'checked_out_at'-'checked_out_by') THEN
            RAISE EXCEPTION 'invalid stay transition';
          END IF; RETURN NEW; END $$;
        CREATE TRIGGER guard_stay BEFORE INSERT OR UPDATE OR DELETE ON reservations.stays FOR EACH ROW EXECUTE FUNCTION reservations.guard_stay();
        DO $$ BEGIN IF EXISTS (SELECT FROM pg_roles WHERE rolname='hv_runtime') THEN
          GRANT SELECT,INSERT,UPDATE ON reservations.stays TO hv_runtime;
        END IF; END $$;
        """);
    protected override void Down(MigrationBuilder m) => throw new NotSupportedException("El historial de estancias debe conservarse.");
}
