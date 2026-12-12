using HospedajeVargas.Api.Orchestration;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Hv.IntegrationTests;
public sealed class ReportingIntegrationTests
{
    [Fact]
    public async Task Historical_occupancy_and_simulated_cash_use_actual_postgres_facts()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await IdentityMigrationTests.MigrateWithHostAsync(db);
        await InitialAdministratorTests.RunBootstrap(db,Guid.NewGuid().ToString("N"));
        await using var sql=new NpgsqlConnection(db);await sql.OpenAsync();
        var actor=(Guid)(await new NpgsqlCommand("SELECT id FROM identity.users WHERE normalized_email='ADMIN@EXAMPLE.TEST'",sql).ExecuteScalarAsync())!;
        var type=Guid.NewGuid();var a=Guid.NewGuid();var b=Guid.NewGuid();var reservation=Guid.NewGuid();var payment=Guid.NewGuid();
        var r100=Guid.NewGuid();var r200=Guid.NewGuid();var rThird=Guid.NewGuid();var payment100=Guid.NewGuid();
        await new NpgsqlCommand($"""
          INSERT INTO rooms.room_types(id,name,normalized_name,description,capacity,active,version) VALUES('{type}','Test','TEST','Sintético',2,true,1);
          INSERT INTO rooms.rooms(id,number,normalized_number,type_id,capacity,active,published,occupancy,cleaning,version) VALUES
            ('{a}','T1','T1','{type}',2,true,false,'LIBRE','LIMPIA',1),('{b}','T2','T2','{type}',2,true,false,'LIBRE','LIMPIA',1);
          INSERT INTO rooms.inventory_history(id,room_id,effective_at,sequence,active,type_id,capacity,operability_snapshot) VALUES
            (gen_random_uuid(),'{a}','2025-01-01T00:00:00Z',1,true,'{type}',2,'OPERATIVA'),(gen_random_uuid(),'{b}','2025-01-01T00:00:00Z',1,true,'{type}',2,'OPERATIVA');
          INSERT INTO website.policies VALUES('report-fixture',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp());
          INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('report-fixture',1,'Sintético','Sintético');
          INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
            VALUES('{reservation}','REPORT-01','{a}',NULL,'{actor}','PRESENCIAL','PENDIENTE',daterange('2025-01-10','2025-01-11','[)'),1,100,'PEN','report-fixture',1,'2025-01-09T12:00:00Z','2025-01-09T12:15:00Z',1);
          INSERT INTO billing.payment_attempts(id,reservation_id,amount,currency,status,scenario,recorded_at,recorded_by) VALUES
            ('{payment}','{reservation}',100,'PEN','APROBADO','STANDARD_DEMO','2025-01-09T13:00:00Z','{actor}'),
            (gen_random_uuid(),'{reservation}',100,'PEN','RECHAZADO','DECLINE_DEMO','2025-01-10T13:00:00Z','{actor}');
          INSERT INTO billing.payment_reversals(id,payment_id,reservation_id,amount,currency,payment_status,recorded_at,reason_code,recorded_by)
            VALUES(gen_random_uuid(),'{payment}','{reservation}',100,'PEN','APROBADO','2025-01-10T14:00:00Z','CANCELLATION','{actor}');
          INSERT INTO reservations.stays(id,reservation_id,room_id,checked_in_at,checked_in_by) VALUES(gen_random_uuid(),'{reservation}','{a}','2025-01-10T20:00:00Z','{actor}');
          UPDATE reservations.stays SET checked_out_at='2025-01-11T14:00:00Z',checked_out_by='{actor}' WHERE reservation_id='{reservation}';
          INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version) VALUES
            ('{r100}','REPORT-02','{a}',NULL,'{actor}','PRESENCIAL','PENDIENTE',daterange('2025-02-10','2025-02-11','[)'),1,100,'PEN','report-fixture',1,'2025-01-10T10:00:00Z','2025-01-10T10:15:00Z',1),
            ('{r200}','REPORT-03','{b}',NULL,'{actor}','TELEFONICO','PENDIENTE',daterange('2025-02-10','2025-02-11','[)'),1,200,'PEN','report-fixture',1,'2025-01-10T10:00:00Z','2025-01-10T10:15:00Z',1),
            ('{rThird}','REPORT-04','{b}',NULL,'{actor}','PRESENCIAL','PENDIENTE',daterange('2025-02-12','2025-02-13','[)'),1,100,'PEN','report-fixture',1,'2025-01-10T10:00:00Z','2025-01-10T10:15:00Z',1);
          INSERT INTO billing.payment_attempts(id,reservation_id,amount,currency,status,scenario,recorded_at,recorded_by) VALUES
            ('{payment100}','{r100}',100,'PEN','APROBADO','STANDARD_DEMO','2025-01-10T15:00:00Z','{actor}'),
            (gen_random_uuid(),'{r100}',100,'PEN','RECHAZADO','DECLINE_DEMO','2025-01-10T14:00:00Z','{actor}'),
            (gen_random_uuid(),'{r200}',200,'PEN','APROBADO','STANDARD_DEMO','2025-01-10T15:00:00Z','{actor}');
          UPDATE reservations.reservations SET status='CONFIRMADA',version=version+1 WHERE id='{r200}';
          INSERT INTO billing.payment_reversals(id,payment_id,reservation_id,amount,currency,payment_status,recorded_at,reason_code,recorded_by)
            VALUES(gen_random_uuid(),'{payment100}','{r100}',100,'PEN','APROBADO','2025-01-11T14:00:00Z','CANCELLATION','{actor}');
          """,sql).ExecuteNonQueryAsync();
        await using var source=NpgsqlDataSource.Create(db);var reports=new ReportingCoordinator(source,new Hv.Rooms.Infrastructure.RoomReportingFacts(),new Hv.Reservations.Infrastructure.ReservationReportingFacts(),new Hv.Billing.Infrastructure.CashReportingFactsReader());
        var from=new DateOnly(2025,1,10);var occupancy=await reports.OccupancyAsync(from,from.AddDays(2),default);
        Assert.NotNull(occupancy);Assert.Equal(1,occupancy.OccupiedRoomNights);Assert.Equal(4,occupancy.EligibleRoomNights);Assert.Equal("25.00",occupancy.Percentage);
        var empty=await reports.OccupancyAsync(new(2024,1,1),new(2024,1,2),default);Assert.Equal(0,empty!.EligibleRoomNights);Assert.Null(empty.Percentage);
        var income=await reports.RevenueAsync(from,from.AddDays(1),default);Assert.Equal("300.00",income.Gross);Assert.Equal("100.00",income.Reversed);Assert.Equal("200.00",income.Net);
        var negative=await reports.RevenueAsync(from.AddDays(1),from.AddDays(2),default);Assert.Equal("0.00",negative.Gross);Assert.Equal("100.00",negative.Reversed);Assert.Equal("-100.00",negative.Net);
        var reservations=await reports.ReservationsAsync(from,from.AddDays(1),null,null,default);Assert.Equal(3,reservations.Groups.Sum(x=>x.Count));Assert.Equal(2,reservations.Groups.Count);
        var planned=Guid.NewGuid();var critical=Guid.NewGuid();
        await new NpgsqlCommand($"""
          INSERT INTO rooms.operational_blocks(id,room_id,kind,start_date,end_date,created_at,created_by,reason,version) VALUES
            ('{planned}','{b}','PLANIFICADO','2025-01-10','2025-01-11','2025-01-10T12:00:00Z','{actor}','Sintético',1),
            ('{critical}','{a}','CRITICO','2025-01-10',NULL,'2025-01-10T12:00:00Z','{actor}','Sintético',1);
          UPDATE rooms.operational_blocks SET closed_at='2025-01-11T06:00:00Z',closed_by='{actor}',close_reason='Sintético',version=version+1 WHERE id IN ('{planned}','{critical}');
          """,sql).ExecuteNonQueryAsync();
        var blocked=await reports.OccupancyAsync(from,from.AddDays(2),default);Assert.Equal(1,blocked!.OccupiedRoomNights);Assert.Equal(3,blocked.EligibleRoomNights);
        await new NpgsqlCommand($"""
          INSERT INTO rooms.inventory_history(id,room_id,effective_at,sequence,active,type_id,capacity,operability_snapshot) VALUES
            (gen_random_uuid(),'{a}','2025-01-12T05:00:00Z',2,false,'{type}',2,'OPERATIVA'),
            (gen_random_uuid(),'{b}','2025-01-12T05:00:00Z',2,false,'{type}',2,'OPERATIVA');
          """,sql).ExecuteNonQueryAsync();
        var inactive=await reports.OccupancyAsync(new(2025,1,12),new(2025,1,13),default);Assert.Null(inactive!.Percentage);Assert.Equal(0,inactive.EligibleRoomNights);
    }
}
