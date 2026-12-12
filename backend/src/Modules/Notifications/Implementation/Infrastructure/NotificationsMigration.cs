using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hv.Notifications.Infrastructure;

public sealed class NotificationsDb(DbContextOptions<NotificationsDb> options) : DbContext(options);

[DbContext(typeof(NotificationsDb))]
[Migration("20261212001300_Notifications")]
public sealed class NotificationsMigration : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        CREATE SCHEMA IF NOT EXISTS notifications;
        CREATE TABLE notifications.notifications (
          id uuid PRIMARY KEY, event_id uuid NOT NULL, recipient_id uuid NOT NULL REFERENCES identity.users(id) ON DELETE RESTRICT,
          kind varchar(60) NOT NULL CHECK(kind IN ('RESERVATION_CONFIRMED','RESERVATION_CANCELLED','RESERVATION_EXPIRED',
            'STAY_CHECKED_OUT','CLEANING_ASSIGNED','CLEANING_COMPLETED','CRITICAL_INCIDENT_OPENED')),
          resource_id uuid NOT NULL, message varchar(500) NOT NULL,
          created_at timestamptz NOT NULL, read_at timestamptz NULL,
          CONSTRAINT ux_notifications_event_recipient UNIQUE(event_id,recipient_id),
          CONSTRAINT ck_notifications_read CHECK(read_at IS NULL OR read_at>=created_at));
        CREATE INDEX ix_notifications_recipient_created ON notifications.notifications(recipient_id,created_at DESC,id DESC);
        CREATE TABLE notifications.consumed_events (
          event_id uuid NOT NULL, consumer varchar(60) NOT NULL, processed_at timestamptz NOT NULL,
          outcome varchar(30) NOT NULL CHECK(outcome IN ('DELIVERED','NO_ELIGIBLE_RECIPIENT')),
          PRIMARY KEY(event_id,consumer));
        DO $$ BEGIN IF EXISTS (SELECT FROM pg_roles WHERE rolname='hv_runtime') THEN
          GRANT SELECT,INSERT,UPDATE ON notifications.notifications TO hv_runtime;
          GRANT SELECT,INSERT ON notifications.consumed_events TO hv_runtime;
        END IF; END $$;
        """);
    protected override void Down(MigrationBuilder m) => throw new NotSupportedException("Los avisos deben conservarse.");
}
