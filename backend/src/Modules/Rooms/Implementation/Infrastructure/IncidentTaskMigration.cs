using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hv.Rooms.Infrastructure;

[DbContext(typeof(CleaningTaskDb))]
[Migration("20261212001200_IncidentTaskReference")]
public sealed class IncidentTaskReference : Migration
{
    protected override void Up(MigrationBuilder m)=>m.Sql("""
        ALTER TABLE rooms.cleaning_tasks ADD CONSTRAINT uq_cleaning_task_room UNIQUE(id,room_id);
        ALTER TABLE rooms.incidents ADD CONSTRAINT fk_incident_task_room
          FOREIGN KEY(task_id,room_id) REFERENCES rooms.cleaning_tasks(id,room_id) ON DELETE RESTRICT;
        CREATE TABLE rooms.incident_reservation_impacts (
          incident_id uuid NOT NULL, reservation_id uuid NOT NULL, room_id uuid NOT NULL,
          FOREIGN KEY(incident_id,room_id) REFERENCES rooms.incidents(id,room_id) ON DELETE RESTRICT,
          FOREIGN KEY(reservation_id,room_id) REFERENCES reservations.reservations(id,room_id) ON DELETE RESTRICT,
          PRIMARY KEY(incident_id,reservation_id));
        DO $$ BEGIN IF EXISTS (SELECT FROM pg_roles WHERE rolname='hv_runtime') THEN
          GRANT SELECT,INSERT ON rooms.incident_reservation_impacts TO hv_runtime;
        END IF; END $$;
        """);
    protected override void Down(MigrationBuilder m)=>throw new NotSupportedException("Las referencias históricas deben conservarse.");
}
