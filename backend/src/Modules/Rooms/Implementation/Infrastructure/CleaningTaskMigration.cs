using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hv.Rooms.Infrastructure;

public sealed class CleaningTaskDb(DbContextOptions<CleaningTaskDb> options) : DbContext(options);

[DbContext(typeof(CleaningTaskDb))]
[Migration("20261212000900_InitialCleaningTasks")]
public sealed class InitialCleaningTasks : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        CREATE TABLE rooms.cleaning_tasks (
          id uuid PRIMARY KEY, stay_id uuid NOT NULL UNIQUE, room_id uuid NOT NULL,
          status varchar(15) NOT NULL CHECK(status IN ('PENDIENTE','EN_LIMPIEZA','COMPLETADA')),
          assigned_to uuid REFERENCES identity.users(id) ON DELETE RESTRICT,
          created_at timestamptz NOT NULL, version bigint NOT NULL CHECK(version>0),
          FOREIGN KEY(stay_id,room_id) REFERENCES reservations.stays(id,room_id) ON DELETE RESTRICT);
        CREATE UNIQUE INDEX ux_open_cleaning_task_room ON rooms.cleaning_tasks(room_id)
          WHERE status IN ('PENDIENTE','EN_LIMPIEZA');
        DO $$ BEGIN IF EXISTS (SELECT FROM pg_roles WHERE rolname='hv_runtime') THEN
          GRANT SELECT,INSERT,UPDATE ON rooms.cleaning_tasks TO hv_runtime;
        END IF; END $$;
        """);
    protected override void Down(MigrationBuilder m) => throw new NotSupportedException("Las tareas de limpieza deben conservarse.");
}
