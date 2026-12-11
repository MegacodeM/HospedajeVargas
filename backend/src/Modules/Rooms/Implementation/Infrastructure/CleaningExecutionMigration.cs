using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hv.Rooms.Infrastructure;

[DbContext(typeof(CleaningTaskDb))]
[Migration("20261212001000_CleaningExecution")]
public sealed class CleaningExecution : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        ALTER TABLE rooms.cleaning_tasks ADD COLUMN started_at timestamptz, ADD COLUMN completed_at timestamptz;
        ALTER TABLE rooms.cleaning_tasks ADD CONSTRAINT ck_cleaning_lifecycle CHECK (
          (status='PENDIENTE' AND started_at IS NULL AND completed_at IS NULL) OR
          (status='EN_LIMPIEZA' AND assigned_to IS NOT NULL AND started_at IS NOT NULL AND completed_at IS NULL) OR
          (status='COMPLETADA' AND assigned_to IS NOT NULL AND started_at IS NOT NULL AND completed_at IS NOT NULL AND completed_at>=started_at));
        CREATE TABLE rooms.cleaning_task_history (
          id uuid PRIMARY KEY, task_id uuid NOT NULL REFERENCES rooms.cleaning_tasks(id) ON DELETE RESTRICT,
          sequence bigint NOT NULL CHECK(sequence>0), action varchar(20) NOT NULL CHECK(action IN ('ASSIGNED','STARTED','COMPLETED')),
          actor_id uuid NOT NULL REFERENCES identity.users(id) ON DELETE RESTRICT,
          assignee_id uuid NOT NULL REFERENCES identity.users(id) ON DELETE RESTRICT, at timestamptz NOT NULL,
          UNIQUE(task_id,sequence));
        CREATE FUNCTION rooms.guard_cleaning_task() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
          IF TG_OP='DELETE' THEN RAISE EXCEPTION 'cleaning tasks are retained'; END IF;
          IF NEW.id<>OLD.id OR NEW.stay_id<>OLD.stay_id OR NEW.room_id<>OLD.room_id OR NEW.created_at<>OLD.created_at OR NEW.version<>OLD.version+1 THEN
            RAISE EXCEPTION 'invalid cleaning task update'; END IF;
          IF NOT ((OLD.status='PENDIENTE' AND NEW.status='PENDIENTE' AND NEW.assigned_to IS NOT NULL AND NEW.started_at IS NULL AND NEW.completed_at IS NULL) OR
                  (OLD.status='PENDIENTE' AND NEW.status='EN_LIMPIEZA' AND OLD.assigned_to=NEW.assigned_to) OR
                  (OLD.status='EN_LIMPIEZA' AND NEW.status='COMPLETADA' AND OLD.assigned_to=NEW.assigned_to AND OLD.started_at=NEW.started_at)) THEN
            RAISE EXCEPTION 'invalid cleaning transition'; END IF; RETURN NEW; END $$;
        CREATE TRIGGER guard_cleaning_task BEFORE UPDATE OR DELETE ON rooms.cleaning_tasks FOR EACH ROW EXECUTE FUNCTION rooms.guard_cleaning_task();
        CREATE FUNCTION rooms.guard_cleaning_history() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'cleaning history is retained'; END $$;
        CREATE TRIGGER guard_cleaning_history BEFORE UPDATE OR DELETE ON rooms.cleaning_task_history FOR EACH ROW EXECUTE FUNCTION rooms.guard_cleaning_history();
        DO $$ BEGIN IF EXISTS (SELECT FROM pg_roles WHERE rolname='hv_runtime') THEN
          GRANT SELECT,INSERT ON rooms.cleaning_task_history TO hv_runtime;
        END IF; END $$;
        """);
    protected override void Down(MigrationBuilder m) => throw new NotSupportedException("El historial de limpieza debe conservarse.");
}
