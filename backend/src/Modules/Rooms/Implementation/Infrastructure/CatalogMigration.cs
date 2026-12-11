using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Hv.Rooms.Infrastructure;
[DbContext(typeof(InventoryDb))]
[Migration("20261211000400_RoomCatalog")]
public sealed class RoomCatalog : Migration
{
    protected override void Up(MigrationBuilder m)=>m.Sql("""
        CREATE TABLE rooms.photos(id uuid PRIMARY KEY,room_id uuid NOT NULL REFERENCES rooms.rooms(id) ON DELETE RESTRICT,
          storage_key varchar(255) NOT NULL UNIQUE,content_type varchar(32) NOT NULL CHECK(content_type='image/png'),
          width int NOT NULL CHECK(width>0),height int NOT NULL CHECK(height>0),byte_size bigint NOT NULL CHECK(byte_size>0),
          sha256 bytea NOT NULL CHECK(octet_length(sha256)=32),created_at timestamptz NOT NULL DEFAULT clock_timestamp(),UNIQUE(id,room_id));
        ALTER TABLE rooms.rooms ADD COLUMN photo_id uuid;
        ALTER TABLE rooms.rooms ADD CONSTRAINT fk_room_photo FOREIGN KEY(photo_id,id) REFERENCES rooms.photos(id,room_id) ON DELETE RESTRICT;
        DO $$ BEGIN IF EXISTS (SELECT FROM pg_roles WHERE rolname='hv_runtime') THEN GRANT SELECT,INSERT ON rooms.photos TO hv_runtime; END IF; END $$;
        """);
    protected override void Down(MigrationBuilder m)=>throw new NotSupportedException("Las fotos y referencias históricas deben conservarse.");
}
