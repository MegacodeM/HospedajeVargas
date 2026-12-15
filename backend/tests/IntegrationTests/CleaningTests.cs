using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using HospedajeVargas.Api.Orchestration;
using Hv.Reservations.Infrastructure;
using Hv.Rooms.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Hv.IntegrationTests;

public sealed class CleaningTests
{
    private sealed record Actor(Guid Id,Guid Session,string Role,HttpClient Client,string Csrf);
    [Fact]
    public async Task Cleaning_and_identity_share_real_tasks_and_transactional_locks()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await IdentityMigrationTests.MigrateWithHostAsync(db);
        await using var sql=new NpgsqlConnection(db);await sql.OpenAsync();
        async Task<object?> Scalar(string query){await using var cmd=new NpgsqlCommand(query,sql);return await cmd.ExecuteScalarAsync();}
        var users=new List<(Guid Id,Guid Session,string Role)>();
        foreach(var role in new[]{"ADMIN","RECEPTIONIST","HOUSEKEEPING","HOUSEKEEPING","HOUSEKEEPING","CUSTOMER"})
        {
            var id=Guid.NewGuid();var session=Guid.NewGuid();var email=$"{id:N}@example.test";
            await Scalar($"""
                INSERT INTO identity.users(id,name,active,role_version,version,created_at,user_name,normalized_user_name,email,normalized_email,email_confirmed,password_hash,security_stamp,concurrency_stamp,phone_number_confirmed,two_factor_enabled,lockout_enabled,access_failed_count)
                VALUES('{id:D}','Sintético {role}',true,1,1,clock_timestamp(),'{email}','{email.ToUpperInvariant()}','{email}','{email.ToUpperInvariant()}',false,'fixture-only','fixture','fixture',false,false,false,0);
                INSERT INTO identity.user_roles(user_id,role_id) SELECT '{id:D}',id FROM identity.roles WHERE name='{role}';
                INSERT INTO identity.sessions(id,user_id,created_at,last_seen_at,role_version) VALUES('{session:D}','{id:D}',clock_timestamp(),clock_timestamp(),1);
                """);users.Add((id,session,role));
        }
        var owner=users[5].Id;var type=Guid.NewGuid();
        await Scalar($"""
            INSERT INTO rooms.room_types(id,name,normalized_name,description,capacity,active,version) VALUES('{type:D}','Limpieza','LIMPIEZA','Sintético',2,true,1);
            INSERT INTO website.policies VALUES('clean-fixture',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp());
            INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('clean-fixture',1,'Sintético','Sintético');
            CREATE TABLE reservations.test_operational_blocks(room_id uuid NOT NULL,kind text NOT NULL,period daterange NOT NULL,closed_at timestamptz);
            """);
        var actors=new List<Actor>();
        async Task<(Guid Room,Guid Task)> Seed(bool viaCheckout=false)
        {
            var room=Guid.NewGuid();var reservation=Guid.NewGuid();var stay=Guid.NewGuid();var task=Guid.NewGuid();var number=room.ToString("N")[..12];
            var occupancy=viaCheckout?"OCUPADA":"LIBRE";var cleaning=viaCheckout?"LIMPIA":"PENDIENTE";
            await Scalar($"""
                INSERT INTO rooms.rooms(id,number,normalized_number,type_id,capacity,active,published,occupancy,cleaning,version) VALUES('{room:D}','{number}','{number}','{type:D}',2,true,false,'{occupancy}','{cleaning}',1);
                INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
                SELECT '{reservation:D}','{reservation:N}','{room:D}','{owner:D}','{owner:D}','WEB','PENDIENTE',daterange(current_date-2,current_date-1,'[)'),1,123.45,'PEN','clean-fixture',1,t,t+interval '15 minutes',1 FROM (SELECT clock_timestamp() AS t) q;
                INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) SELECT id,room_id,period,status FROM reservations.reservations WHERE id='{reservation:D}';
                UPDATE reservations.reservations SET status='CONFIRMADA',version=version+1 WHERE id='{reservation:D}';
                UPDATE reservations.reservations SET status='CHECK_IN',version=version+1 WHERE id='{reservation:D}';
                INSERT INTO reservations.stays(id,reservation_id,room_id,checked_in_at,checked_in_by) VALUES('{stay:D}','{reservation:D}','{room:D}',clock_timestamp()-interval '1 day','{users[1].Id:D}');
                """);
            if(viaCheckout)
            {
                using var request=new HttpRequestMessage(HttpMethod.Post,$"operations/reservations/{reservation:D}/check-out"){Content=JsonContent.Create(new {})};
                request.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString("D"));request.Headers.Add("X-CSRF-TOKEN",actors[1].Csrf);
                using var response=await actors[1].Client.SendAsync(request);Assert.Equal(HttpStatusCode.OK,response.StatusCode);
                task=(await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("cleaningTaskId").GetGuid();
            }
            else await Scalar($"""
                UPDATE reservations.stays SET checked_out_at=clock_timestamp(),checked_out_by='{users[1].Id:D}' WHERE id='{stay:D}';
                UPDATE reservations.reservations SET status='FINALIZADA',version=version+1 WHERE id='{reservation:D}';
                INSERT INTO rooms.cleaning_tasks(id,stay_id,room_id,status,created_at,version) VALUES('{task:D}','{stay:D}','{room:D}','PENDIENTE',clock_timestamp(),1);
                """);
            return(room,task);
        }
        using var rsa=RSA.Create(2048);var csr=new CertificateRequest("CN=localhost",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        using var cert=csr.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2),DateTimeOffset.UtcNow.AddHours(1));var password=Guid.NewGuid().ToString("N");
        using var tls=X509CertificateLoader.LoadPkcs12(cert.Export(X509ContentType.Pfx,password),password);
        var (app,url)=await ReservationFixtureHost.StartAsync(db,tls);
        try
        {
            foreach(var user in users)
            {
                var client=new HttpClient(new HttpClientHandler{ServerCertificateCustomValidationCallback=(_,c,_,_)=>c?.GetCertHashString()==cert.GetCertHashString()}){BaseAddress=url};
                client.DefaultRequestHeaders.Add("X-Test-Actor",user.Id.ToString());client.DefaultRequestHeaders.Add("X-Test-Session",user.Session.ToString());client.DefaultRequestHeaders.Add("X-Test-Role",user.Role);
                var csrf=(await client.GetFromJsonAsync<JsonElement>("auth/csrf")).GetProperty("requestToken").GetString()!;actors.Add(new(user.Id,user.Session,user.Role,client,csrf));
            }
            async Task<HttpResponseMessage> Send(Actor actor,HttpMethod method,string path,object body,Guid? key=null,bool csrf=true)
            {
                using var request=new HttpRequestMessage(method,path){Content=JsonContent.Create(body)};
                if(key is Guid k)request.Headers.Add("Idempotency-Key",k.ToString("D"));if(csrf)request.Headers.Add("X-CSRF-TOKEN",actor.Csrf);return await actor.Client.SendAsync(request);
            }
            Task<HttpResponseMessage> Assign(Actor a,Guid task,Guid worker,long version,bool csrf=true)=>Send(a,HttpMethod.Put,$"operations/cleaning-tasks/{task:D}/assignee",new {assigneeId=worker,version},csrf:csrf);
            Task<HttpResponseMessage> Action(Actor a,Guid task,string action,Guid key)=>Send(a,HttpMethod.Post,$"housekeeping/tasks/{task:D}/{action}",new {},key);
            Task<HttpResponseMessage> Update(Actor a,Guid user,object body)=>Send(a,HttpMethod.Patch,$"admin/users/{user:D}",body);
            var a=await Seed(true);var b=await Seed();
            var arrival=Guid.NewGuid();
            await Scalar($"""
                INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
                SELECT '{arrival:D}','{arrival:N}','{b.Room:D}','{owner:D}','{owner:D}','WEB','PENDIENTE',daterange((clock_timestamp() AT TIME ZONE 'America/Lima')::date+1,(clock_timestamp() AT TIME ZONE 'America/Lima')::date+2,'[)'),1,123.45,'PEN','clean-fixture',1,t,t+interval '15 minutes',1 FROM (SELECT clock_timestamp() AS t) q;
                INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) SELECT id,room_id,period,status FROM reservations.reservations WHERE id='{arrival:D}';
                """);
            var list=await actors[1].Client.GetFromJsonAsync<JsonElement>("operations/cleaning-tasks?page=1&pageSize=20");
            Assert.Equal(2,list.GetProperty("total").GetInt32());Assert.Equal(b.Task,list.GetProperty("items")[0].GetProperty("id").GetGuid());
            Assert.NotEqual(JsonValueKind.Null,list.GetProperty("items")[0].GetProperty("nextArrival").ValueKind);
            using(var anonymous=new HttpClient(new HttpClientHandler{ServerCertificateCustomValidationCallback=(_,c,_,_)=>c?.GetCertHashString()==cert.GetCertHashString()}){BaseAddress=url})
                Assert.Equal(HttpStatusCode.Unauthorized,(await anonymous.GetAsync("operations/housekeeping-candidates")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden,(await actors[5].Client.GetAsync("operations/housekeeping-candidates")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden,(await actors[1].Client.GetAsync("housekeeping/tasks")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden,(await Action(actors[1],a.Task,"start",Guid.NewGuid())).StatusCode);
            var candidates=await actors[1].Client.GetFromJsonAsync<JsonElement>("operations/housekeeping-candidates");
            Assert.Equal(3,candidates.GetProperty("total").GetInt32());Assert.All(candidates.GetProperty("items").EnumerateArray(),x=>Assert.Equal(2,x.EnumerateObject().Count()));
            Assert.Equal(HttpStatusCode.BadRequest,(await Assign(actors[1],a.Task,actors[2].Id,1,false)).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict,(await Assign(actors[1],a.Task,actors[5].Id,1)).StatusCode);
            Assert.Equal(HttpStatusCode.OK,(await Assign(actors[1],a.Task,actors[2].Id,1)).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict,(await Assign(actors[1],a.Task,actors[5].Id,2)).StatusCode);
            Assert.Equal(actors[2].Id,await Scalar($"SELECT assigned_to FROM rooms.cleaning_tasks WHERE id='{a.Task:D}'"));
            Assert.Equal(HttpStatusCode.Conflict,(await Assign(actors[1],a.Task,actors[3].Id,1)).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict,(await Update(actors[0],actors[2].Id,new {active=false,version=1})).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict,(await Update(actors[0],actors[2].Id,new {role="RECEPTIONIST",version=1})).StatusCode);
            Assert.Equal(HttpStatusCode.OK,(await Assign(actors[1],a.Task,actors[3].Id,2)).StatusCode);
            Assert.Equal(HttpStatusCode.OK,(await Update(actors[0],actors[2].Id,new {active=false,version=1})).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict,(await Assign(actors[1],b.Task,actors[2].Id,1)).StatusCode);
            Assert.Equal(2,(await actors[1].Client.GetFromJsonAsync<JsonElement>("operations/housekeeping-candidates")).GetProperty("total").GetInt32());
            var own=await actors[3].Client.GetFromJsonAsync<JsonElement>("housekeeping/tasks");Assert.Single(own.GetProperty("items").EnumerateArray());
            Assert.DoesNotContain("guest",own.ToString(),StringComparison.OrdinalIgnoreCase);
            Assert.Equal(0,(await actors[4].Client.GetFromJsonAsync<JsonElement>("housekeeping/tasks")).GetProperty("total").GetInt32());
            Assert.Equal(HttpStatusCode.NotFound,(await Action(actors[4],a.Task,"start",Guid.NewGuid())).StatusCode);
            var startKey=Guid.NewGuid();Assert.Equal(HttpStatusCode.OK,(await Action(actors[3],a.Task,"start",startKey)).StatusCode);
            using(var replay=await Action(actors[3],a.Task,"start",startKey)){Assert.Equal(HttpStatusCode.OK,replay.StatusCode);Assert.True(replay.Headers.Contains("Idempotency-Replayed"));}
            Assert.Equal("EN_LIMPIEZA",await Scalar($"SELECT cleaning FROM rooms.rooms WHERE id='{a.Room:D}'"));
            Assert.Equal(HttpStatusCode.Conflict,(await Update(actors[0],actors[3].Id,new {active=false,version=1})).StatusCode);
            using(var scope=app.Services.CreateScope())
            {
                var reservations=scope.ServiceProvider.GetRequiredService<ReservationDb>();var inventory=scope.ServiceProvider.GetRequiredService<InventoryDb>();var tasks=scope.ServiceProvider.GetRequiredService<CleaningTaskDb>();
                await using var tx=await reservations.Database.BeginTransactionAsync();
                await inventory.Database.UseTransactionAsync(tx.GetDbTransaction());await tasks.Database.UseTransactionAsync(tx.GetDbTransaction());
                var commitments=new ReservationInventoryCommitments(new ReservationCommitments(reservations),new StayStore(reservations),new StayRoomOperations(inventory,tasks));
                Assert.False(await commitments.AllowsChangeAsync(a.Room,type,2,false,CancellationToken.None));await tx.RollbackAsync();
            }
            Assert.Equal(HttpStatusCode.Conflict,(await Assign(actors[1],a.Task,actors[4].Id,4)).StatusCode);
            await Scalar($"INSERT INTO reservations.test_operational_blocks VALUES('{a.Room:D}','CRITICAL',daterange(current_date,current_date+1,'[)'),NULL)");
            var finishKey1=Guid.NewGuid();var finishKey2=Guid.NewGuid();
            var finishes=await Task.WhenAll(Action(actors[3],a.Task,"complete",finishKey1),Action(actors[3],a.Task,"complete",finishKey2));
            Assert.Single(finishes,x=>x.StatusCode==HttpStatusCode.OK);Assert.Single(finishes,x=>x.StatusCode==HttpStatusCode.Conflict);
            var original=(await finishes.Single(x=>x.StatusCode==HttpStatusCode.OK).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("completedAt").GetString();
            var winningKey=finishes[0].StatusCode==HttpStatusCode.OK?finishKey1:finishKey2;
            using(var replay=await Action(actors[3],a.Task,"complete",winningKey))
            {
                Assert.Equal(HttpStatusCode.OK,replay.StatusCode);Assert.True(replay.Headers.Contains("Idempotency-Replayed"));
                Assert.Equal(original,(await replay.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("completedAt").GetString());
            }
            Assert.Equal("LIMPIA",await Scalar($"SELECT cleaning FROM rooms.rooms WHERE id='{a.Room:D}'"));
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM rooms.cleaning_tasks WHERE id='{a.Task:D}' AND started_at IS NOT NULL AND completed_at IS NOT NULL AND completed_at>=started_at"));
            Assert.Equal("LIBRE",await Scalar($"SELECT occupancy FROM rooms.rooms WHERE id='{a.Room:D}'"));
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM reservations.test_operational_blocks WHERE room_id='{a.Room:D}' AND closed_at IS NULL"));
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM rooms.cleaning_task_history WHERE task_id='{a.Task:D}' AND action='COMPLETED'"));
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM rooms.outbox_events WHERE resource_id='{a.Task:D}' AND type='CleaningCompleted'"));
            Assert.Equal(HttpStatusCode.OK,(await Update(actors[0],actors[3].Id,new {active=false,version=1})).StatusCode);
            var rollback=await Seed();Assert.Equal(HttpStatusCode.OK,(await Assign(actors[1],rollback.Task,actors[4].Id,1)).StatusCode);
            await Scalar("CREATE FUNCTION reporting.fail_cleaning_test() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'synthetic'; END $$; CREATE TRIGGER fail_cleaning_test BEFORE INSERT ON reporting.audit_entries FOR EACH ROW EXECUTE FUNCTION reporting.fail_cleaning_test()");
            Assert.Equal(HttpStatusCode.ServiceUnavailable,(await Action(actors[4],rollback.Task,"start",Guid.NewGuid())).StatusCode);
            Assert.Equal("PENDIENTE",await Scalar($"SELECT status FROM rooms.cleaning_tasks WHERE id='{rollback.Task:D}'"));
            Assert.Equal("PENDIENTE",await Scalar($"SELECT cleaning FROM rooms.rooms WHERE id='{rollback.Room:D}'"));
            await Scalar("DROP TRIGGER fail_cleaning_test ON reporting.audit_entries");
            Assert.Equal(HttpStatusCode.OK,(await Action(actors[4],rollback.Task,"start",Guid.NewGuid())).StatusCode);
            Assert.Equal(HttpStatusCode.OK,(await Action(actors[4],rollback.Task,"complete",Guid.NewGuid())).StatusCode);
            var concurrent=await Seed();var assignment=Assign(actors[1],concurrent.Task,actors[4].Id,1);var disable=Update(actors[0],actors[4].Id,new {active=false,version=1});
            var pair=await Task.WhenAll(assignment,disable);
            Assert.True((pair[0].StatusCode==HttpStatusCode.OK && pair[1].StatusCode==HttpStatusCode.Conflict) || (pair[0].StatusCode==HttpStatusCode.Conflict && pair[1].StatusCode==HttpStatusCode.OK));
            Assert.Equal(0L,await Scalar("SELECT count(*) FROM rooms.cleaning_tasks t JOIN identity.users u ON u.id=t.assigned_to WHERE t.status IN ('PENDIENTE','EN_LIMPIEZA') AND NOT u.active"));
            Assert.Equal(0L,await Scalar("SELECT count(*) FROM (SELECT stay_id FROM rooms.cleaning_tasks GROUP BY stay_id HAVING count(*)>1) x"));
            Assert.Equal(0L,await Scalar("SELECT count(*) FROM rooms.cleaning_tasks t JOIN identity.user_roles ur ON ur.user_id=t.assigned_to JOIN identity.roles r ON r.id=ur.role_id WHERE t.status IN ('PENDIENTE','EN_LIMPIEZA') AND r.name<>'HOUSEKEEPING'"));
            Assert.Equal(0L,await Scalar("SELECT count(*) FROM rooms.cleaning_tasks t JOIN rooms.rooms r ON r.id=t.room_id WHERE (t.status='PENDIENTE' AND r.cleaning<>'PENDIENTE') OR (t.status='EN_LIMPIEZA' AND r.cleaning<>'EN_LIMPIEZA')"));
        }
        finally {foreach(var actor in actors)actor.Client.Dispose();await app.StopAsync();await app.DisposeAsync();}
    }
}
