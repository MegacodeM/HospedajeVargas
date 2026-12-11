using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Hv.Reservations.Infrastructure;
public sealed class ReservationDb(DbContextOptions<ReservationDb> options) : DbContext(options);
[DbContext(typeof(ReservationDb))]
[Migration("20261211000500_ReservationCore")]
public sealed class ReservationCore : Migration
{
    protected override void Up(MigrationBuilder m)=>m.Sql("""
        CREATE EXTENSION IF NOT EXISTS btree_gist;
        CREATE TABLE reservations.reservations(
          id uuid PRIMARY KEY,code varchar(40) NOT NULL UNIQUE,room_id uuid NOT NULL REFERENCES rooms.rooms(id) ON DELETE RESTRICT,
          owner_id uuid NULL REFERENCES identity.users(id) ON DELETE RESTRICT,registered_by uuid NOT NULL REFERENCES identity.users(id) ON DELETE RESTRICT,
          channel varchar(15) NOT NULL CHECK(channel IN ('WEB','PRESENCIAL','TELEFONICO')),
          status varchar(15) NOT NULL CHECK(status IN ('PENDIENTE','CONFIRMADA','CHECK_IN','CANCELADA','EXPIRADA','FINALIZADA')),
          period daterange NOT NULL CHECK(NOT isempty(period) AND lower_inc(period) AND NOT upper_inc(period) AND NOT lower_inf(period) AND NOT upper_inf(period) AND upper(period)-lower(period) BETWEEN 1 AND 30),
          guests int NOT NULL CHECK(guests BETWEEN 1 AND 100),total numeric(12,2) NOT NULL CHECK(total>0),currency char(3) NOT NULL CHECK(currency='PEN'),
          policy_version varchar(60) NOT NULL,policy_text_revision bigint NOT NULL,created_at timestamptz NOT NULL,expires_at timestamptz NOT NULL CHECK(expires_at=created_at+interval '15 minutes'),
          version bigint NOT NULL CHECK(version>0),
          CHECK((channel='WEB' AND owner_id IS NOT NULL AND owner_id=registered_by) OR (channel IN ('PRESENCIAL','TELEFONICO') AND owner_id IS NULL)),
          FOREIGN KEY(policy_version,policy_text_revision) REFERENCES website.policy_texts(policy_version,revision) ON DELETE RESTRICT,
          UNIQUE(id,room_id),UNIQUE(id,room_id,period,status),UNIQUE(id,total,currency));
        CREATE TABLE reservations.room_allocations(
          reservation_id uuid PRIMARY KEY,room_id uuid NOT NULL,period daterange NOT NULL,reservation_status varchar(15) NOT NULL,
          active boolean GENERATED ALWAYS AS (reservation_status IN ('PENDIENTE','CONFIRMADA','CHECK_IN')) STORED,
          FOREIGN KEY(reservation_id,room_id,period,reservation_status) REFERENCES reservations.reservations(id,room_id,period,status) ON UPDATE CASCADE ON DELETE RESTRICT,
          CONSTRAINT ex_room_allocation EXCLUDE USING gist(room_id WITH =,period WITH &&) WHERE (active));
        CREATE TABLE reservations.guest_contacts(reservation_id uuid PRIMARY KEY REFERENCES reservations.reservations(id) ON DELETE RESTRICT,
          contact_name varchar(120) NOT NULL CHECK(length(trim(contact_name))>0),guest_name varchar(120) NOT NULL CHECK(length(trim(guest_name))>0),
          email varchar(254),phone varchar(30),CHECK((email IS NOT NULL AND length(trim(email))>0) OR (phone IS NOT NULL AND length(trim(phone))>0)));
        CREATE TABLE reservations.price_nights(reservation_id uuid NOT NULL REFERENCES reservations.reservations(id) ON DELETE RESTRICT,
          night_date date NOT NULL,amount numeric(12,2) NOT NULL CHECK(amount>0 AND amount<=999999.99),kind varchar(8) NOT NULL,
          base_rate_id uuid REFERENCES billing.base_rates(id) ON DELETE RESTRICT,festive_rate_id uuid REFERENCES billing.festive_rates(id) ON DELETE RESTRICT,
          PRIMARY KEY(reservation_id,night_date),CHECK((kind='BASE' AND base_rate_id IS NOT NULL AND festive_rate_id IS NULL) OR (kind='FESTIVE' AND base_rate_id IS NULL AND festive_rate_id IS NOT NULL)));
        CREATE TABLE reservations.reservation_history(id uuid PRIMARY KEY,reservation_id uuid NOT NULL REFERENCES reservations.reservations(id) ON DELETE RESTRICT,
          sequence bigint NOT NULL CHECK(sequence>0),from_status varchar(15),to_status varchar(15) NOT NULL,at timestamptz NOT NULL,
          actor_id uuid REFERENCES identity.users(id) ON DELETE RESTRICT,reason_code varchar(60),reason varchar(500),UNIQUE(reservation_id,sequence),
          CHECK((from_status IS NULL AND to_status='PENDIENTE') OR (from_status='PENDIENTE' AND to_status IN ('EXPIRADA','CONFIRMADA','CANCELADA')) OR
                (from_status='CONFIRMADA' AND to_status IN ('CHECK_IN','CANCELADA')) OR (from_status='CHECK_IN' AND to_status='FINALIZADA')));
        CREATE INDEX ix_reservation_expiry ON reservations.reservations(expires_at,id) WHERE status='PENDIENTE';
        CREATE INDEX ix_reservation_owner ON reservations.reservations(owner_id,lower(period),id);
        CREATE FUNCTION reservations.guard_reservation_update() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
          IF TG_OP='DELETE' THEN RAISE EXCEPTION 'reservation history is retained'; END IF;
          IF OLD.status='PENDIENTE' AND NEW.status='EXPIRADA' AND OLD.expires_at>clock_timestamp() THEN RAISE EXCEPTION 'reservation has not expired'; END IF;
          IF (to_jsonb(OLD)-'status'-'version') IS DISTINCT FROM (to_jsonb(NEW)-'status'-'version') OR NEW.version<>OLD.version+1 OR NOT (
             (OLD.status='PENDIENTE' AND NEW.status IN ('EXPIRADA','CONFIRMADA','CANCELADA')) OR
             (OLD.status='CONFIRMADA' AND NEW.status IN ('CHECK_IN','CANCELADA')) OR (OLD.status='CHECK_IN' AND NEW.status='FINALIZADA'))
          THEN RAISE EXCEPTION 'invalid reservation transition'; END IF; RETURN NEW; END $$;
        CREATE TRIGGER guard_reservation_update BEFORE UPDATE OR DELETE ON reservations.reservations FOR EACH ROW EXECUTE FUNCTION reservations.guard_reservation_update();
        CREATE FUNCTION reservations.guard_reservation_insert() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
          IF NEW.status<>'PENDIENTE' OR NEW.version<>1 THEN RAISE EXCEPTION 'reservation must start pending'; END IF; RETURN NEW; END $$;
        CREATE TRIGGER guard_reservation_insert BEFORE INSERT ON reservations.reservations FOR EACH ROW EXECUTE FUNCTION reservations.guard_reservation_insert();
        CREATE FUNCTION reservations.guard_history() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'immutable reservation history'; END $$;
        CREATE TRIGGER immutable_reservation_history BEFORE UPDATE OR DELETE ON reservations.reservation_history FOR EACH ROW EXECUTE FUNCTION reservations.guard_history();
        CREATE TRIGGER immutable_price_nights BEFORE UPDATE OR DELETE ON reservations.price_nights FOR EACH ROW EXECUTE FUNCTION reservations.guard_history();
        CREATE TRIGGER immutable_guest_contacts BEFORE UPDATE OR DELETE ON reservations.guest_contacts FOR EACH ROW EXECUTE FUNCTION reservations.guard_history();
        DO $$ BEGIN IF EXISTS (SELECT FROM pg_roles WHERE rolname='hv_runtime') THEN
          GRANT SELECT,INSERT,UPDATE ON reservations.reservations,reservations.room_allocations TO hv_runtime;
          GRANT SELECT,INSERT ON reservations.guest_contacts,reservations.price_nights,reservations.reservation_history TO hv_runtime;
        END IF; END $$;
        """);
    protected override void Down(MigrationBuilder m)=>throw new NotSupportedException("El historial de reservas debe conservarse.");
}
