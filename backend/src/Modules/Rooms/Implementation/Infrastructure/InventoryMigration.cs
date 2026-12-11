using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Hv.Rooms.Infrastructure;

[DbContext(typeof(InventoryDb))]
[Migration("202612110001_RoomInventory")]
public sealed class RoomInventory : Migration
{
    protected override void Up(MigrationBuilder builder) => builder.Sql("""
        CREATE TABLE rooms.room_types (
            id uuid PRIMARY KEY, name varchar(120) NOT NULL CHECK(length(trim(name))>0),
            normalized_name varchar(120) UNIQUE NOT NULL, description varchar(2000) NOT NULL,
            capacity integer NOT NULL CHECK(capacity BETWEEN 1 AND 100), active boolean NOT NULL DEFAULT true,
            version bigint NOT NULL DEFAULT 1 CHECK(version>0));
        CREATE TABLE rooms.rooms (
            id uuid PRIMARY KEY, number varchar(20) NOT NULL CHECK(length(trim(number))>0),
            normalized_number varchar(20) NOT NULL UNIQUE, type_id uuid NOT NULL REFERENCES rooms.room_types ON DELETE RESTRICT,
            capacity integer NOT NULL CHECK(capacity BETWEEN 1 AND 100), active boolean NOT NULL DEFAULT true,
            published boolean NOT NULL DEFAULT false CHECK(NOT published OR active),
            occupancy varchar(10) NOT NULL DEFAULT 'LIBRE' CHECK(occupancy IN ('LIBRE','OCUPADA')),
            cleaning varchar(15) NOT NULL CHECK(cleaning IN ('LIMPIA','PENDIENTE','EN_LIMPIEZA')),
            version bigint NOT NULL DEFAULT 1 CHECK(version>0), created_at timestamptz NOT NULL DEFAULT clock_timestamp());
        CREATE INDEX ix_rooms_type ON rooms.rooms(type_id);
        CREATE TABLE rooms.inventory_history (
            id uuid PRIMARY KEY, room_id uuid NOT NULL REFERENCES rooms.rooms ON DELETE RESTRICT,
            effective_at timestamptz NOT NULL DEFAULT clock_timestamp(), sequence bigint NOT NULL CHECK(sequence>0),
            active boolean NOT NULL, type_id uuid NOT NULL REFERENCES rooms.room_types ON DELETE RESTRICT,
            capacity integer NOT NULL CHECK(capacity BETWEEN 1 AND 100),
            operability_snapshot varchar(20) NOT NULL CHECK(operability_snapshot IN ('OPERATIVA','MANTENIMIENTO','FUERA_DE_SERVICIO')),
            block_id uuid NULL, UNIQUE(room_id,sequence));
        DO $$ BEGIN IF EXISTS (SELECT FROM pg_roles WHERE rolname='hv_runtime') THEN
            GRANT SELECT,INSERT,UPDATE ON rooms.rooms,rooms.room_types TO hv_runtime;
            GRANT SELECT,INSERT ON rooms.inventory_history TO hv_runtime;
        END IF; END $$;
        """);
    protected override void Down(MigrationBuilder builder) => throw new NotSupportedException("Requiere rollback compatible con el historial.");
}
