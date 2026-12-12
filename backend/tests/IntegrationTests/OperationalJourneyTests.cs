using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Npgsql;
using SkiaSharp;
using Testcontainers.PostgreSql;
using Xunit;

namespace Hv.IntegrationTests;
public sealed partial class HttpsCsrfTests
{
    [Fact]
    public async Task Normal_host_room_reservation_stay_cleaning_and_operational_block()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await IdentityMigrationTests.MigrateWithHostAsync(db);
        var password=Guid.NewGuid().ToString("N");await InitialAdministratorTests.RunBootstrap(db,password);
        await using var sql=new NpgsqlConnection(db);await sql.OpenAsync();
        async Task<object?> Scalar(string query){await using var cmd=new NpgsqlCommand(query,sql);return await cmd.ExecuteScalarAsync();}
        async Task Notification(Guid resource,string kind,Guid recipient)
        {
            var query=$"SELECT count(*) FROM notifications.notifications WHERE resource_id='{resource:D}' AND recipient_id='{recipient:D}' AND kind='{kind}'";
            for(var i=0;i<100 && (long)(await Scalar(query))! == 0;i++) await Task.Delay(200);
            Assert.Equal(1L,await Scalar(query));
        }
        await Scalar("INSERT INTO website.policies VALUES('journey-fixture',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp()); INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('journey-fixture',1,'Contenido sintético','Condiciones sintéticas')");
        using var rsa=RSA.Create(2048);var csr=new CertificateRequest("CN=localhost",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        using var cert=csr.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2),DateTimeOffset.UtcNow.AddHours(1));
        var dir=Directory.CreateTempSubdirectory("hv-journey-");var ring=Directory.CreateDirectory(Path.Combine(dir.FullName,"keys")).FullName;var media=Directory.CreateDirectory(Path.Combine(dir.FullName,"media")).FullName;var pfx=Path.Combine(dir.FullName,"temporary.pfx");
        System.Diagnostics.Process? host=null;
        try
        {
            await File.WriteAllBytesAsync(pfx,cert.Export(X509ContentType.Pfx,password));var port=FreePort();host=StartHost(port,pfx,password,ring,db,media,true);
            using var handler=new HttpClientHandler{ServerCertificateCustomValidationCallback=(_,c,_,_)=>c?.GetCertHashString()==cert.GetCertHashString()};
            using var client=new HttpClient(handler){BaseAddress=new Uri($"https://127.0.0.1:{port}/api/v1/")};await WaitReady(client,port,host);
            async Task<JsonElement> Get(string path)=>await client.GetFromJsonAsync<JsonElement>(path);
            async Task<string> Token()=>(await Get("auth/csrf")).GetProperty("requestToken").GetString()!;
            async Task<(HttpStatusCode Status,JsonElement Body)> Send(HttpMethod method,string path,object body,bool key=false)
            {
                using var request=new HttpRequestMessage(method,path){Content=JsonContent.Create(body)};request.Headers.Add("X-CSRF-TOKEN",await Token());if(key)request.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString("D"));
                using var response=await client.SendAsync(request);return(response.StatusCode,response.IsSuccessStatusCode && response.StatusCode!=HttpStatusCode.NoContent?await response.Content.ReadFromJsonAsync<JsonElement>():default);
            }
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Post,"auth/login",new {email="admin@example.test",password})).Status);
            using(var anonymous=new HttpClient(new HttpClientHandler{ServerCertificateCustomValidationCallback=(_,c,_,_)=>c?.GetCertHashString()==cert.GetCertHashString()}){BaseAddress=client.BaseAddress})
                Assert.Equal(HttpStatusCode.Unauthorized,(await anonymous.GetAsync("operations/board")).StatusCode);
            var type=(await Send(HttpMethod.Post,"admin/room-types",new {name="Viaje",description="Habitación sintética",capacity=2})).Body.GetProperty("id").GetGuid();
            var room=(await Send(HttpMethod.Post,"admin/rooms",new {number="J01",typeId=type,capacity=2,initialCleaning="LIMPIA",inspectionConfirmed=true})).Body.GetProperty("id").GetGuid();
            var other=(await Send(HttpMethod.Post,"admin/rooms",new {number="A02",typeId=type,capacity=2,initialCleaning="LIMPIA",inspectionConfirmed=true})).Body.GetProperty("id").GetGuid();
            using var bitmap=new SKBitmap(4,4);bitmap.Erase(SKColors.Blue);using var image=SKImage.FromBitmap(bitmap);using var png=image.Encode(SKEncodedImageFormat.Png,90);
            using(var form=new MultipartFormDataContent())
            {
                form.Add(new ByteArrayContent(png.ToArray()),"file","synthetic.png");form.Add(new StringContent("1"),"version");
                using var request=new HttpRequestMessage(HttpMethod.Put,$"admin/rooms/{room:D}/photo"){Content=form};request.Headers.Add("X-CSRF-TOKEN",await Token());
                Assert.Equal(HttpStatusCode.OK,(await client.SendAsync(request)).StatusCode);
            }
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Put,$"admin/room-types/{type:D}/base-rate",new {amount="100.00",expectedVersion=0})).Status);
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Put,$"admin/rooms/{room:D}/publication",new {published=true,version=2})).Status);
            var page1=await Get("operations/board?page=1&pageSize=1");
            Assert.Equal(2,page1.GetProperty("total").GetInt32());Assert.Equal(1,page1.GetProperty("page").GetInt32());Assert.Equal(1,page1.GetProperty("pageSize").GetInt32());
            Assert.Equal(TimeSpan.Zero,page1.GetProperty("asOf").GetDateTimeOffset().Offset);
            Assert.Equal(other,page1.GetProperty("rooms")[0].GetProperty("id").GetGuid());
            var page2=await Get("operations/board?page=2&pageSize=1");Assert.Equal(room,page2.GetProperty("rooms")[0].GetProperty("id").GetGuid());Assert.Equal(type,page2.GetProperty("rooms")[0].GetProperty("typeId").GetGuid());
            Assert.Empty((await Get("operations/board?page=3&pageSize=1")).GetProperty("rooms").EnumerateArray());
            Assert.Equal(HttpStatusCode.BadRequest,(await client.GetAsync("operations/board?date=bad")).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,(await client.GetAsync("operations/board?pageSize=51")).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,(await client.GetAsync("operations/board?unexpected=1")).StatusCode);
            var local=TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow,TimeZoneInfo.FindSystemTimeZoneById("America/Lima"));var today=DateOnly.FromDateTime(local.DateTime);var tomorrow=today.AddDays(1);
            var availability=$"public/availability?arrival={today:yyyy-MM-dd}&departure={tomorrow:yyyy-MM-dd}&guests=1";
            Assert.Single((await Get(availability)).GetProperty("items").EnumerateArray());
            var quote=await Get($"operations/quote?roomId={room:D}&arrival={today:yyyy-MM-dd}&departure={tomorrow:yyyy-MM-dd}&guests=1");
            var created=await Send(HttpMethod.Post,"operations/reservations",new {roomId=room,arrival=today,departure=tomorrow,guests=1,quoteToken=quote.GetProperty("quoteToken").GetString(),guestName="Huésped sintético",contact=new {email="visitor@example.test",phone=(string?)null},channel="PRESENCIAL",contactName="Contacto sintético"},true);
            Assert.Equal(HttpStatusCode.Created,created.Status);var reservation=created.Body.GetProperty("id").GetGuid();
            Assert.Equal(HttpStatusCode.Created,(await Send(HttpMethod.Post,$"reservations/{reservation:D}/payments",new {scenario="STANDARD_DEMO"},true)).Status);
            var notifyingAdmin=(Guid)(await Scalar("SELECT id FROM identity.users WHERE normalized_email='ADMIN@EXAMPLE.TEST'"))!;
            await Notification(reservation,"RESERVATION_CONFIRMED",notifyingAdmin);
            var before=await Get($"operations/board?date={today:yyyy-MM-dd}");Assert.Contains(before.GetProperty("arrivals").EnumerateArray(),x=>x.GetProperty("id").GetGuid()==reservation);
            var checkin=await Send(HttpMethod.Post,$"operations/reservations/{reservation:D}/check-in",new {identityVerified=true},true);
            if(TimeOnly.FromDateTime(local.DateTime)<new TimeOnly(14,0))
            {
                Assert.Equal(HttpStatusCode.Conflict,checkin.Status);return;
            }
            Assert.Equal(HttpStatusCode.OK,checkin.Status);
            var occupied=await Get($"operations/board?date={tomorrow:yyyy-MM-dd}");
            Assert.Equal("OCUPADA",occupied.GetProperty("rooms").EnumerateArray().Single(x=>x.GetProperty("id").GetGuid()==room).GetProperty("occupancy").GetString());
            Assert.Contains(occupied.GetProperty("departures").EnumerateArray(),x=>x.GetProperty("id").GetGuid()==reservation && x.GetProperty("status").GetString()=="CHECK_IN");
            var checkout=await Send(HttpMethod.Post,$"operations/reservations/{reservation:D}/check-out",new {},true);Assert.Equal(HttpStatusCode.OK,checkout.Status);
            await Notification(reservation,"STAY_CHECKED_OUT",notifyingAdmin);
            var task=checkout.Body.GetProperty("cleaningTaskId").GetGuid();
            var afterCheckout=await Get("operations/board");var dirty=afterCheckout.GetProperty("rooms").EnumerateArray().Single(x=>x.GetProperty("id").GetGuid()==room);
            Assert.Equal("LIBRE",dirty.GetProperty("occupancy").GetString());Assert.Equal("PENDIENTE",dirty.GetProperty("cleaning").GetString());
            Assert.False(dirty.TryGetProperty("available",out _));Assert.Empty((await Get(availability)).GetProperty("items").EnumerateArray());
            Assert.Contains(afterCheckout.GetProperty("tasks").EnumerateArray(),x=>x.GetProperty("id").GetGuid()==task);
            var worker=await Send(HttpMethod.Post,"admin/users",new {name="Limpieza sintética",email="cleaner@example.test",password,role="HOUSEKEEPING"});Assert.Equal(HttpStatusCode.Created,worker.Status);
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Put,$"operations/cleaning-tasks/{task:D}/assignee",new {assigneeId=worker.Body.GetProperty("id").GetGuid(),version=1})).Status);
            await Notification(task,"CLEANING_ASSIGNED",worker.Body.GetProperty("id").GetGuid());
            var cleaningMessage=(string)(await Scalar($"SELECT message FROM notifications.notifications WHERE resource_id='{task:D}' AND kind='CLEANING_ASSIGNED'"))!;
            Assert.DoesNotContain("Huésped sintético",cleaningMessage,StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("visitor@example.test",cleaningMessage,StringComparison.OrdinalIgnoreCase);
            var future=today.AddDays(3);var futureEnd=future.AddDays(1);
            var futureQuote=await Get($"operations/quote?roomId={room:D}&arrival={future:yyyy-MM-dd}&departure={futureEnd:yyyy-MM-dd}&guests=1");
            var futureCreated=await Send(HttpMethod.Post,"operations/reservations",new {roomId=room,arrival=future,departure=futureEnd,guests=1,quoteToken=futureQuote.GetProperty("quoteToken").GetString(),guestName="Huésped sintético",contact=new {email="future@example.test",phone=(string?)null},channel="PRESENCIAL",contactName="Contacto sintético"},true);
            Assert.Equal(HttpStatusCode.Created,futureCreated.Status);var futureReservation=futureCreated.Body.GetProperty("id").GetGuid();
            Assert.Equal(HttpStatusCode.Created,(await Send(HttpMethod.Post,$"reservations/{futureReservation:D}/payments",new {scenario="STANDARD_DEMO"},true)).Status);
            var futureBoard=await Get($"operations/board?date={future:yyyy-MM-dd}");
            Assert.Contains(futureBoard.GetProperty("arrivals").EnumerateArray(),x=>x.GetProperty("id").GetGuid()==futureReservation);
            Assert.Equal("LIBRE",futureBoard.GetProperty("rooms").EnumerateArray().Single(x=>x.GetProperty("id").GetGuid()==room).GetProperty("occupancy").GetString());
            Assert.Equal("PENDIENTE",futureBoard.GetProperty("rooms").EnumerateArray().Single(x=>x.GetProperty("id").GetGuid()==room).GetProperty("cleaning").GetString());
            Assert.Empty((await Get($"operations/board?date={future:yyyy-MM-dd}&page=1&pageSize=1")).GetProperty("arrivals").EnumerateArray());
            Assert.Contains((await Get($"operations/board?date={future:yyyy-MM-dd}&page=2&pageSize=1")).GetProperty("arrivals").EnumerateArray(),x=>x.GetProperty("id").GetGuid()==futureReservation);
            Assert.DoesNotContain("future@example.test",futureBoard.ToString(),StringComparison.OrdinalIgnoreCase);
            Assert.Equal(HttpStatusCode.NoContent,(await Send(HttpMethod.Post,"auth/logout",new {})).Status);
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Post,"auth/login",new {email="cleaner@example.test",password})).Status);
            Assert.Equal(HttpStatusCode.Forbidden,(await client.GetAsync("operations/board")).StatusCode);
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Post,$"housekeeping/tasks/{task:D}/start",new {},true)).Status);
            Assert.Equal(HttpStatusCode.NotFound,(await Send(HttpMethod.Post,$"operations/rooms/{room:D}/incidents",new {taskId=Guid.NewGuid(),severity="NORMAL",description="Incidencia sintética"},true)).Status);
            var critical=await Send(HttpMethod.Post,$"operations/rooms/{room:D}/incidents",new {taskId=task,severity="CRITICA",description="Incidencia sintética"},true);
            Assert.Equal(HttpStatusCode.Created,critical.Status);var incident=critical.Body.GetProperty("id").GetGuid();
            await Notification(incident,"CRITICAL_INCIDENT_OPENED",notifyingAdmin);
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM rooms.incident_reservation_impacts WHERE incident_id='{incident:D}' AND reservation_id='{futureReservation:D}'"));
            Assert.Equal("CONFIRMADA",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{futureReservation:D}'"));
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM rooms.outbox_events WHERE resource_id='{incident:D}' AND type='CriticalIncidentOpened' AND cardinality(recipient_ids)>0"));
            Assert.Equal(HttpStatusCode.Forbidden,(await Send(HttpMethod.Post,$"admin/incidents/{incident:D}/resolve",new {verified=true,reason="Inspección"},true)).Status);
            Assert.Equal(HttpStatusCode.NoContent,(await Send(HttpMethod.Post,"auth/logout",new {})).Status);
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Post,"auth/login",new {email="admin@example.test",password})).Status);
            var duringCleaning=await Get($"operations/board?date={future:yyyy-MM-dd}");
            var running=duringCleaning.GetProperty("rooms").EnumerateArray().Single(x=>x.GetProperty("id").GetGuid()==room);
            Assert.Equal("EN_LIMPIEZA",running.GetProperty("cleaning").GetString());Assert.Equal("FUERA_DE_SERVICIO",running.GetProperty("operability").GetString());
            Assert.Contains(duringCleaning.GetProperty("conflicts").EnumerateArray(),x=>x.GetProperty("roomId").GetGuid()==room && x.GetProperty("code").GetString()=="BLOCKED_FOR_DATE");
            Assert.Equal(HttpStatusCode.NoContent,(await Send(HttpMethod.Post,"auth/logout",new {})).Status);
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Post,"auth/login",new {email="cleaner@example.test",password})).Status);
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Post,$"housekeeping/tasks/{task:D}/complete",new {},true)).Status);
            await Notification(task,"CLEANING_COMPLETED",worker.Body.GetProperty("id").GetGuid());
            Assert.Equal(HttpStatusCode.NoContent,(await Send(HttpMethod.Post,"auth/logout",new {})).Status);
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Post,"auth/login",new {email="admin@example.test",password})).Status);
            var afterCleaning=await Get("operations/board");var clean=afterCleaning.GetProperty("rooms").EnumerateArray().Single(x=>x.GetProperty("id").GetGuid()==room);
            Assert.Equal("LIMPIA",clean.GetProperty("cleaning").GetString());Assert.Equal("FUERA_DE_SERVICIO",clean.GetProperty("operability").GetString());
            Assert.Contains(afterCleaning.GetProperty("incidents").EnumerateArray(),x=>x.GetProperty("id").GetGuid()==incident);
            Assert.Contains(afterCleaning.GetProperty("conflicts").EnumerateArray(),x=>x.GetProperty("roomId").GetGuid()==room && x.GetProperty("code").GetString()=="AFFECTED_RESERVATION");
            Assert.DoesNotContain(afterCleaning.GetProperty("tasks").EnumerateArray(),x=>x.GetProperty("id").GetGuid()==task);
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM rooms.operational_blocks WHERE room_id='{room:D}' AND kind='CRITICO' AND closed_at IS NULL"));
            var currentRoom=(await Get("admin/rooms")).GetProperty("items").EnumerateArray().Single(x=>x.GetProperty("id").GetGuid()==room);
            var publication=await Send(HttpMethod.Put,$"admin/rooms/{room:D}/publication",new {published=true,version=currentRoom.GetProperty("version").GetInt64()});
            Assert.Equal(HttpStatusCode.OK,publication.Status);Assert.Equal("FUERA_DE_SERVICIO",publication.Body.GetProperty("operability").GetString());
            Assert.Empty((await Get(availability)).GetProperty("items").EnumerateArray());
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Post,$"admin/incidents/{incident:D}/resolve",new {verified=true,reason="Inspección sintética"},true)).Status);
            var afterResolve=await Get("operations/board");Assert.Equal("OPERATIVA",afterResolve.GetProperty("rooms").EnumerateArray().Single(x=>x.GetProperty("id").GetGuid()==room).GetProperty("operability").GetString());
            Assert.Single((await Get(availability)).GetProperty("items").EnumerateArray());
            var blocked=await Send(HttpMethod.Post,$"admin/rooms/{room:D}/maintenance",new {startDate=today,endDate=tomorrow,reason="Trabajo sintético"},true);
            Assert.Equal(HttpStatusCode.Created,blocked.Status);Assert.Empty((await Get(availability)).GetProperty("items").EnumerateArray());
            var inMaintenance=await Get("operations/board");Assert.Equal("MANTENIMIENTO",inMaintenance.GetProperty("rooms").EnumerateArray().Single(x=>x.GetProperty("id").GetGuid()==room).GetProperty("operability").GetString());
            Assert.Contains(inMaintenance.GetProperty("conflicts").EnumerateArray(),x=>x.GetProperty("roomId").GetGuid()==room && x.GetProperty("code").GetString()=="BLOCKED_FOR_DATE");
            var tomorrowBoard=await Get($"operations/board?date={tomorrow:yyyy-MM-dd}");
            Assert.Equal("MANTENIMIENTO",tomorrowBoard.GetProperty("rooms").EnumerateArray().Single(x=>x.GetProperty("id").GetGuid()==room).GetProperty("operability").GetString());
            Assert.DoesNotContain(tomorrowBoard.GetProperty("conflicts").EnumerateArray(),x=>x.GetProperty("roomId").GetGuid()==room && x.GetProperty("code").GetString()=="BLOCKED_FOR_DATE");
            var block=blocked.Body.GetProperty("id").GetGuid();Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Post,$"admin/maintenance/{block:D}/close",new {verified=true,reason="Inspección sintética"},true)).Status);
            var afterMaintenance=await Get("operations/board");Assert.Equal("OPERATIVA",afterMaintenance.GetProperty("rooms").EnumerateArray().Single(x=>x.GetProperty("id").GetGuid()==room).GetProperty("operability").GetString());
            Assert.Single((await Get(availability)).GetProperty("items").EnumerateArray());
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Post,$"reservations/{futureReservation:D}/cancel",new {confirmed=true,reason="Motivo sintético"},true)).Status);
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM billing.payment_reversals WHERE reservation_id='{futureReservation:D}'"));
            await Notification(futureReservation,"RESERVATION_CANCELLED",notifyingAdmin);
            foreach(var action in new[]{"IDENTITY_LOGIN","IDENTITY_STAFF_CREATE","ROOM_TYPE_CREATE","ROOM_CREATE","ROOM_PHOTO","ROOM_PUBLISH","RATE_BASE_UPDATE","RESERVATION_CREATE","PAYMENT_SIMULATE","STAY_CHECK_IN","STAY_CHECK_OUT","CLEANING_ASSIGN","CLEANING_START","CLEANING_COMPLETE","INCIDENT_CREATE","INCIDENT_RESOLVE","MAINTENANCE_CREATE","MAINTENANCE_CLOSE","RESERVATION_CANCEL","PAYMENT_REVERSED"})
                Assert.True((long)(await Scalar($"SELECT count(*) FROM reporting.audit_entries WHERE action='{action}' AND outcome='SUCCESS'"))!>0,$"Falta acción {action}");
            Assert.Equal("LIMPIA",await Scalar($"SELECT cleaning FROM rooms.rooms WHERE id='{room:D}'"));
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM rooms.cleaning_tasks WHERE id='{task:D}' AND status='COMPLETADA'"));
            var admin=(Guid)(await Scalar("SELECT id FROM identity.users WHERE normalized_email='ADMIN@EXAMPLE.TEST'"))!;var old=Guid.NewGuid();var oldStay=Guid.NewGuid();
            await Scalar($"""
                INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
                SELECT '{old:D}','{old:N}','{other:D}',NULL,'{admin:D}','PRESENCIAL','PENDIENTE',daterange((clock_timestamp() AT TIME ZONE 'America/Lima')::date-3,(clock_timestamp() AT TIME ZONE 'America/Lima')::date,'[)'),1,100,'PEN','journey-fixture',1,t,t+interval '15 minutes',1 FROM (SELECT clock_timestamp()-interval '4 days' AS t) q;
                INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) SELECT id,room_id,period,status FROM reservations.reservations WHERE id='{old:D}';
                INSERT INTO billing.payment_attempts(id,reservation_id,amount,currency,status,scenario,recorded_at,recorded_by) SELECT gen_random_uuid(),id,total,currency,'APROBADO','STANDARD_DEMO',created_at+interval '1 minute','{admin:D}' FROM reservations.reservations WHERE id='{old:D}';
                UPDATE reservations.reservations SET status='CONFIRMADA',version=version+1 WHERE id='{old:D}';
                UPDATE reservations.reservations SET status='CHECK_IN',version=version+1 WHERE id='{old:D}';
                INSERT INTO reservations.stays(id,reservation_id,room_id,checked_in_at,checked_in_by) VALUES('{oldStay:D}','{old:D}','{other:D}',clock_timestamp()-interval '3 days','{admin:D}');
                UPDATE rooms.rooms SET occupancy='OCUPADA',version=version+1 WHERE id='{other:D}';
                """);
            var overdue=await Get("operations/board");
            Assert.Equal("OCUPADA",overdue.GetProperty("rooms").EnumerateArray().Single(x=>x.GetProperty("id").GetGuid()==other).GetProperty("occupancy").GetString());
            Assert.Contains(overdue.GetProperty("departures").EnumerateArray(),x=>x.GetProperty("id").GetGuid()==old && x.GetProperty("checkedInAt").ValueKind!=JsonValueKind.Null);
            var boardLocal=TimeZoneInfo.ConvertTime(overdue.GetProperty("asOf").GetDateTimeOffset(),TimeZoneInfo.FindSystemTimeZoneById("America/Lima"));
            if(TimeOnly.FromDateTime(boardLocal.DateTime)>new TimeOnly(12,0))
                Assert.Contains(overdue.GetProperty("conflicts").EnumerateArray(),x=>x.GetProperty("roomId").GetGuid()==other && x.GetProperty("code").GetString()=="OVERDUE_STAY");
            else Assert.DoesNotContain(overdue.GetProperty("conflicts").EnumerateArray(),x=>x.GetProperty("roomId").GetGuid()==other && x.GetProperty("code").GetString()=="OVERDUE_STAY");
            var reception=await Send(HttpMethod.Post,"admin/users",new {name="Recepción sintética",email="reception@example.test",password,role="RECEPTIONIST"});Assert.Equal(HttpStatusCode.Created,reception.Status);
            Assert.Equal(HttpStatusCode.NoContent,(await Send(HttpMethod.Post,"auth/logout",new {})).Status);
            Assert.Equal(HttpStatusCode.OK,(await Send(HttpMethod.Post,"auth/login",new {email="reception@example.test",password})).Status);
            Assert.Equal(2,(await Get("operations/board")).GetProperty("total").GetInt32());
        }
        finally {Stop(host);try{dir.Delete(true);}catch(IOException){}catch(UnauthorizedAccessException){}}
    }
}
