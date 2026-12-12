using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Hv.Billing.Contracts;
using Hv.Billing.Application;
using Hv.Website.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SkiaSharp;
using Testcontainers.PostgreSql;
using Xunit;
namespace Hv.IntegrationTests;
public sealed class ReservationHttpConcurrencyTests
{
    private sealed record Actor(Guid Id,Guid Session,string Role,HttpClient Client,string Csrf);
    [Fact] public async Task Independent_https_requests_obey_room_exclusion_and_idempotency()
    {
        await using var pg=new PostgreSqlBuilder().WithImage("postgres:18.1").WithPassword(Guid.NewGuid().ToString("N"))
            .WithCreateParameterModifier(c=>{foreach(var ports in c.HostConfig.PortBindings.Values)foreach(var p in ports)p.HostIP="127.0.0.1";}).Build();
        await pg.StartAsync();var db=pg.GetConnectionString();await IdentityMigrationTests.MigrateWithHostAsync(db);
        await InitialAdministratorTests.RunBootstrap(db,Guid.NewGuid().ToString("N"));
        await using var sql=new NpgsqlConnection(db);await sql.OpenAsync();
        async Task<object?> Scalar(string text){await using var cmd=new NpgsqlCommand(text,sql);return await cmd.ExecuteScalarAsync();}
        var type=Guid.NewGuid();var room=Guid.NewGuid();
        await Scalar($"""
            INSERT INTO rooms.room_types(id,name,normalized_name,description,capacity,active,version) VALUES('{type:D}','Prueba','PRUEBA','Sintético',3,true,1);
            INSERT INTO rooms.rooms(id,number,normalized_number,type_id,capacity,active,published,occupancy,cleaning,version) VALUES('{room:D}','A','A','{type:D}',3,true,true,'LIBRE','LIMPIA',1);
            INSERT INTO website.policies VALUES('http-fixture',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp());
            INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('http-fixture',1,'Texto sintético','Condiciones sintéticas');
            INSERT INTO billing.base_rates(id,type_id,amount,version) VALUES(gen_random_uuid(),'{type:D}',100.00,1);
            CREATE TABLE reservations.test_operational_blocks(room_id uuid NOT NULL,period daterange NOT NULL,kind text NOT NULL,closed_at timestamptz NULL);
            """);
        var actors=new List<(Guid Id,Guid Session,string Role)>();
        for(var i=0;i<21;i++)
        {
            var id=Guid.NewGuid();var session=Guid.NewGuid();var name=$"TEST{i}@EXAMPLE.TEST";var role=i==20?"CUSTOMER":"RECEPTIONIST";
            await Scalar($"""
                INSERT INTO identity.users(id,name,active,role_version,version,created_at,user_name,normalized_user_name,email,normalized_email,email_confirmed,password_hash,security_stamp,concurrency_stamp,phone_number_confirmed,two_factor_enabled,lockout_enabled,access_failed_count)
                VALUES('{id:D}','Usuario sintético',true,1,1,clock_timestamp(),'{name}','{name}','{name}','{name}',false,'fixture-only','fixture','fixture',false,false,false,0);
                INSERT INTO identity.user_roles(user_id,role_id) SELECT '{id:D}',id FROM identity.roles WHERE name='{role}';
                INSERT INTO identity.sessions(id,user_id,created_at,last_seen_at,role_version) VALUES('{session:D}','{id:D}',clock_timestamp(),clock_timestamp(),1);
                """);
            actors.Add((id,session,role));
        }
        using var rsa=RSA.Create(2048);var csr=new CertificateRequest("CN=localhost",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        using var cert=csr.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2),DateTimeOffset.UtcNow.AddHours(1));
        var temporaryPassword=Guid.NewGuid().ToString("N");
        using var tlsCertificate=X509CertificateLoader.LoadPkcs12(cert.Export(X509ContentType.Pfx,temporaryPassword),temporaryPassword);
        var (app,url)=await ReservationFixtureHost.StartAsync(db,tlsCertificate);var clients=new List<Actor>();var mediaDirectory=Directory.CreateTempSubdirectory("hv-availability-media-");
        try
        {
            using(var bitmap=new SKBitmap(3,3))
            {
                bitmap.Erase(SKColors.Blue);using var image=SKImage.FromBitmap(bitmap);using var png=image.Encode(SKEncodedImageFormat.Png,90);
                var files=new CoverStore(mediaDirectory.FullName,AppContext.BaseDirectory);
                await using var input=new MemoryStream(png.ToArray());var photo=await files.PrepareAsync(input,default);await files.PublishAsync(photo,default);
                await using var insert=new NpgsqlCommand("INSERT INTO rooms.photos(id,room_id,storage_key,content_type,width,height,byte_size,sha256) VALUES(@id,@room,@key,'image/png',@width,@height,@size,@hash); UPDATE rooms.rooms SET photo_id=@id WHERE id=@room",sql);
                insert.Parameters.AddWithValue("id",photo.Id);insert.Parameters.AddWithValue("room",room);insert.Parameters.AddWithValue("key",$"rooms/{photo.Id:D}.png");
                insert.Parameters.AddWithValue("width",photo.Width);insert.Parameters.AddWithValue("height",photo.Height);insert.Parameters.AddWithValue("size",(long)photo.Bytes.Length);insert.Parameters.AddWithValue("hash",photo.Sha256);
                await insert.ExecuteNonQueryAsync();
            }
            foreach(var actor in actors)
            {
                var handler=new HttpClientHandler {ServerCertificateCustomValidationCallback=(_,c,_,_)=>c?.GetCertHashString()==cert.GetCertHashString()};
                var client=new HttpClient(handler){BaseAddress=url};client.DefaultRequestHeaders.Add("X-Test-Actor",actor.Id.ToString("D"));
                client.DefaultRequestHeaders.Add("X-Test-Session",actor.Session.ToString("D"));client.DefaultRequestHeaders.Add("X-Test-Role",actor.Role);
                var csrf=(await client.GetFromJsonAsync<JsonElement>("auth/csrf")).GetProperty("requestToken").GetString()!;
                clients.Add(new(actor.Id,actor.Session,actor.Role,client,csrf));
            }
            using(var anonymousHandler=new HttpClientHandler{ServerCertificateCustomValidationCallback=(_,c,_,_)=>c?.GetCertHashString()==cert.GetCertHashString()})
            using(var anonymous=new HttpClient(anonymousHandler){BaseAddress=url})
            {
                var date=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow,TimeZoneInfo.FindSystemTimeZoneById("America/Lima")).DateTime).AddDays(1);
                var page=await anonymous.GetFromJsonAsync<JsonElement>($"public/availability?arrival={date:yyyy-MM-dd}&departure={date.AddDays(1):yyyy-MM-dd}&guests=2");
                var item=Assert.Single(page.GetProperty("items").EnumerateArray());var roomData=item.GetProperty("room");
                Assert.False(roomData.TryGetProperty("number",out _));Assert.False(roomData.TryGetProperty("typeId",out _));Assert.Equal(room,roomData.GetProperty("id").GetGuid());
            }
            async Task<string> Quote(Actor actor,DateOnly arrival,Guid? selectedRoom=null)
            {
                await using var scope=app.Services.CreateAsyncScope();var quote=scope.ServiceProvider.GetRequiredService<IQuoteFacade>();
                return (await quote.QuoteAsync(new(selectedRoom??room,arrival,arrival.AddDays(2),2),"STAFF",actor.Id,default)).Token;
            }
            async Task<(int Status,Guid Id,bool HasNewQuote)> Send(Actor actor,DateOnly arrival,string quote,Guid key,string channel="PRESENCIAL",Guid? selectedRoom=null)
            {
                using var req=new HttpRequestMessage(HttpMethod.Post,"operations/reservations") {Content=JsonContent.Create(new {roomId=selectedRoom??room,arrival,departure=arrival.AddDays(2),guests=2,quoteToken=quote,guestName="Huésped sintético",contact=new {email="contacto@example.test",phone=(string?)null},channel,contactName="Contacto sintético"})};
                req.Headers.Add("X-CSRF-TOKEN",actor.Csrf);req.Headers.Add("Idempotency-Key",key.ToString("D"));using var response=await actor.Client.SendAsync(req);
                var id=response.StatusCode==HttpStatusCode.Created?(await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid():Guid.Empty;
                var newQuote=false;
                if(response.StatusCode==HttpStatusCode.Conflict && response.Content.Headers.ContentType?.MediaType=="application/problem+json")
                    newQuote=(await response.Content.ReadFromJsonAsync<JsonElement>()).TryGetProperty("newQuote",out _);
                return ((int)response.StatusCode,id,newQuote);
            }
            var start=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow,TimeZoneInfo.FindSystemTimeZoneById("America/Lima")).DateTime).AddDays(10);
            var initialQuote=await Quote(clients[0],start);
            using(var noCsrf=new HttpRequestMessage(HttpMethod.Post,"operations/reservations") {Content=JsonContent.Create(new {roomId=room,arrival=start,departure=start.AddDays(2),guests=2,quoteToken=initialQuote,guestName="Huésped sintético",contact=new {email="contacto@example.test",phone=(string?)null},channel="PRESENCIAL",contactName="Contacto sintético"})})
            {
                noCsrf.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString("D"));
                Assert.Equal(HttpStatusCode.BadRequest,(await clients[0].Client.SendAsync(noCsrf)).StatusCode);
            }
            (Actor Actor,DateOnly Date,string Quote,Guid Key,Guid Id)? first=null;
            for(var round=0;round<10;round++)
            {
                var date=start.AddDays(round*3);var left=clients[0];var right=clients[1];var quoteA=await Quote(left,date);var quoteB=await Quote(right,date);
                var keyA=Guid.NewGuid();var keyB=Guid.NewGuid();var results=await Task.WhenAll(Send(left,date,quoteA,keyA),Send(right,date,quoteB,keyB));
                Assert.Single(results,r=>r.Status==201);Assert.Single(results,r=>r.Status==409);
                if(first is null)first=results[0].Status==201?(left,date,quoteA,keyA,results[0].Id):(right,date,quoteB,keyB,results[1].Id);
            }
            var batchDate=start.AddDays(40);var staff=clients.Take(20).ToArray();var quotes=new List<string>();foreach(var actor in staff)quotes.Add(await Quote(actor,batchDate));
            var twenty=await Task.WhenAll(staff.Select((actor,i)=>Send(actor,batchDate,quotes[i],Guid.NewGuid(),"TELEFONICO")));
            Assert.Single(twenty,r=>r.Status==201);Assert.Equal(19,twenty.Count(r=>r.Status==409));
            var adjacent=batchDate.AddDays(2);Assert.Equal(201,(await Send(staff[0],adjacent,await Quote(staff[0],adjacent),Guid.NewGuid())).Status);
            var replay=first!.Value;var expiresBefore=await Scalar($"SELECT expires_at FROM reservations.reservations WHERE id='{replay.Id:D}'");
            var same=await Send(replay.Actor,replay.Date,replay.Quote,replay.Key);
            Assert.Equal(201,same.Status);Assert.Equal(replay.Id,same.Id);
            Assert.Equal(expiresBefore,await Scalar($"SELECT expires_at FROM reservations.reservations WHERE id='{replay.Id:D}'"));
            Assert.Equal(true,await Scalar($"SELECT expires_at-created_at=interval '15 minutes' FROM reservations.reservations WHERE id='{replay.Id:D}'"));
            Assert.Equal(409,(await Send(replay.Actor,replay.Date,replay.Quote,replay.Key,"TELEFONICO")).Status);
            Assert.Equal(0L,await Scalar("SELECT count(*) FROM reservations.room_allocations a JOIN reservations.room_allocations b ON a.room_id=b.room_id AND a.reservation_id<b.reservation_id AND a.active AND b.active AND a.period && b.period"));
            Assert.Equal(12L,await Scalar("SELECT count(*) FROM reservations.room_allocations WHERE active"));
            Assert.True((long)(await Scalar("SELECT count(*) FROM reservations.reservations WHERE channel='TELEFONICO'"))!>=1);
            var staffList=await staff[0].Client.GetFromJsonAsync<JsonElement>("reservations?page=1&pageSize=20&status=PENDIENTE");
            Assert.Equal(12,staffList.GetProperty("total").GetInt32());
            Assert.Equal(HttpStatusCode.OK,(await staff[0].Client.GetAsync($"reservations/{replay.Id:D}")).StatusCode);
            var customer=clients[20];var webDate=start.AddDays(50);
            await using(var scope=app.Services.CreateAsyncScope())
            {
                var facade=scope.ServiceProvider.GetRequiredService<IQuoteFacade>();var q=await facade.QuoteAsync(new(room,webDate,webDate.AddDays(2),2),"PUBLIC",null,default);
                using var request=new HttpRequestMessage(HttpMethod.Post,"reservations") {Content=JsonContent.Create(new {roomId=room,arrival=webDate,departure=webDate.AddDays(2),guests=2,quoteToken=q.Token,guestName="Cliente sintético",contact=new {email="cliente@example.test",phone=(string?)null}})};
                request.Headers.Add("X-CSRF-TOKEN",customer.Csrf);request.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString("D"));
                using var response=await customer.Client.SendAsync(request);Assert.Equal(HttpStatusCode.Created,response.StatusCode);
                var own=(await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
                Assert.Equal(customer.Id,(Guid)(await Scalar($"SELECT owner_id FROM reservations.reservations WHERE id='{own:D}'"))!);
                Assert.Equal(HttpStatusCode.NotFound,(await customer.Client.GetAsync($"reservations/{replay.Id:D}")).StatusCode);
            }
            await Scalar($"UPDATE rooms.rooms SET published=false WHERE id='{room:D}'");
            var offlineDate=start.AddDays(55);Assert.Equal(201,(await Send(staff[0],offlineDate,await Quote(staff[0],offlineDate),Guid.NewGuid(),"TELEFONICO")).Status);
            await Scalar($"UPDATE rooms.rooms SET published=true WHERE id='{room:D}'");
            var localToday=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow,TimeZoneInfo.FindSystemTimeZoneById("America/Lima")).DateTime);
            await Scalar($"UPDATE rooms.rooms SET occupancy='OCUPADA',cleaning='PENDIENTE' WHERE id='{room:D}'");
            async Task<int> Available(DateOnly arrival)
            {
                var path=$"operations/availability?arrival={arrival:yyyy-MM-dd}&departure={arrival.AddDays(1):yyyy-MM-dd}&guests=1";
                return (await staff[0].Client.GetFromJsonAsync<JsonElement>(path)).GetProperty("total").GetInt32();
            }
            Assert.Equal(0,await Available(localToday));Assert.Equal(1,await Available(localToday.AddDays(1)));
            Assert.Equal(0,await Available(start.AddDays(1)));Assert.Equal(1,await Available(start.AddDays(2)));
            var capacityQuery=$"operations/availability?arrival={localToday.AddDays(1):yyyy-MM-dd}&departure={localToday.AddDays(2):yyyy-MM-dd}&guests=4";
            Assert.Equal(0,(await staff[0].Client.GetFromJsonAsync<JsonElement>(capacityQuery)).GetProperty("total").GetInt32());
            await Scalar($"UPDATE rooms.rooms SET occupancy='LIBRE' WHERE id='{room:D}'");Assert.Equal(0,await Available(localToday));
            await Scalar($"UPDATE rooms.rooms SET cleaning='LIMPIA' WHERE id='{room:D}'");Assert.Equal(1,await Available(localToday));
            await Scalar($"INSERT INTO reservations.test_operational_blocks(room_id,period,kind) VALUES('{room:D}',daterange(CURRENT_DATE,CURRENT_DATE+100,'[)'),'CRITICAL')");
            Assert.Equal(0,await Available(localToday.AddDays(1)));
            await Scalar($"UPDATE reservations.test_operational_blocks SET closed_at=clock_timestamp() WHERE room_id='{room:D}'");
            Assert.Equal(1,await Available(localToday.AddDays(1)));
            var blockedDay=localToday.AddDays(3);
            await Scalar($"INSERT INTO reservations.test_operational_blocks(room_id,period,kind) VALUES('{room:D}',daterange('{blockedDay:yyyy-MM-dd}','{blockedDay.AddDays(2):yyyy-MM-dd}','[)'),'PLANNED'),('{room:D}',daterange('{blockedDay:yyyy-MM-dd}','{blockedDay.AddDays(2):yyyy-MM-dd}','[)'),'PLANNED')");
            Assert.Equal(0,await Available(blockedDay));Assert.Equal(1,await Available(blockedDay.AddDays(2)));
            await Scalar($"UPDATE reservations.test_operational_blocks SET closed_at=clock_timestamp() WHERE ctid=(SELECT ctid FROM reservations.test_operational_blocks WHERE room_id='{room:D}' AND kind='PLANNED' AND closed_at IS NULL LIMIT 1)");
            Assert.Equal(0,await Available(blockedDay));
            await Scalar($"UPDATE reservations.test_operational_blocks SET closed_at=clock_timestamp() WHERE room_id='{room:D}' AND kind='PLANNED'");
            Assert.Equal(1,await Available(blockedDay));
            var malformedDate=start.AddDays(60);var validQuote=await Quote(staff[0],malformedDate);
            var badQuote=validQuote[..20]+(validQuote[20]=='a'?'b':'a')+validQuote[21..];
            Assert.Equal(400,(await Send(staff[0],malformedDate,badQuote,Guid.NewGuid())).Status);
            async Task WaitBlocked()
            {
                for(var i=0;i<100;i++) {if((long)(await Scalar("SELECT count(*) FROM pg_stat_activity WHERE datname=current_database() AND cardinality(pg_blocking_pids(pid))>0"))!>0)return;await Task.Delay(50);}
                throw new TimeoutException("No se observó espera de bloqueo.");
            }
            var priceDate=start.AddDays(64);var oldPrice=await Quote(staff[0],priceDate);
            await using(var lockConnection=new NpgsqlConnection(db))
            {
                await lockConnection.OpenAsync();await using var lockTx=await lockConnection.BeginTransactionAsync();
                await using(var change=new NpgsqlCommand($"""
                    SELECT id FROM rooms.room_types WHERE id='{type:D}' FOR UPDATE;
                    SELECT pg_advisory_xact_lock(hashtextextended('{type:D}',70426));
                    UPDATE billing.base_rates SET retired_at=clock_timestamp() WHERE type_id='{type:D}' AND retired_at IS NULL;
                    INSERT INTO billing.base_rates(id,type_id,amount,version) VALUES(gen_random_uuid(),'{type:D}',120.00,2);
                    """,lockConnection,lockTx))await change.ExecuteNonQueryAsync();
                var waiting=Send(staff[0],priceDate,oldPrice,Guid.NewGuid());await WaitBlocked();await lockTx.CommitAsync();
                var changed=await waiting;Assert.Equal(409,changed.Status);Assert.True(changed.HasNewQuote);
            }
            Assert.Equal(200m,(decimal)(await Scalar($"SELECT total FROM reservations.reservations WHERE id='{replay.Id:D}'"))!);
            Assert.Equal(1L,await Scalar($"SELECT policy_text_revision FROM reservations.reservations WHERE id='{replay.Id:D}'"));
            Assert.Equal(2L,await Scalar($"SELECT count(*) FROM reservations.price_nights WHERE reservation_id='{replay.Id:D}' AND amount=100.00 AND kind='BASE'"));
            var policyDate=start.AddDays(68);var oldPolicy=await Quote(staff[0],policyDate);
            await using(var lockConnection=new NpgsqlConnection(db))
            {
                await lockConnection.OpenAsync();await using var lockTx=await lockConnection.BeginTransactionAsync();
                await using(var change=new NpgsqlCommand("""
                    SELECT version FROM website.projection_versions WHERE name='website' FOR UPDATE;
                    INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('http-fixture',2,'Otra frase sintética','Condiciones sintéticas');
                    UPDATE website.projection_versions SET version=version+1 WHERE name='website';
                    """,lockConnection,lockTx))await change.ExecuteNonQueryAsync();
                var waiting=Send(staff[0],policyDate,oldPolicy,Guid.NewGuid());await WaitBlocked();await lockTx.CommitAsync();
                var changed=await waiting;Assert.Equal(409,changed.Status);Assert.True(changed.HasNewQuote);
            }
            Assert.Equal("Condiciones sintéticas\nTexto sintético",await Scalar($"SELECT p.operational_text || E'\\n' || p.display_text FROM reservations.reservations r JOIN website.policy_texts p ON p.policy_version=r.policy_version AND p.revision=r.policy_text_revision WHERE r.id='{replay.Id:D}'"));
            var historicalReplay=await Send(replay.Actor,replay.Date,replay.Quote,replay.Key);
            Assert.Equal(201,historicalReplay.Status);Assert.Equal(replay.Id,historicalReplay.Id);
            var clockDate=start.AddDays(72);string shortlyExpiring;
            await using(var scope=app.Services.CreateAsyncScope())
            {
                var facade=scope.ServiceProvider.GetRequiredService<IQuoteFacade>();var token=scope.ServiceProvider.GetRequiredService<IQuoteToken>();
                var q=await facade.QuoteAsync(new(room,clockDate,clockDate.AddDays(2),2),"STAFF",staff[0].Id,default);
                shortlyExpiring=token.Protect(q.Snapshot with {ExpiresAt=DateTimeOffset.UtcNow.AddSeconds(1)});
            }
            await using(var lockConnection=new NpgsqlConnection(db))
            {
                await lockConnection.OpenAsync();await using var lockTx=await lockConnection.BeginTransactionAsync();
                await using(var hold=new NpgsqlCommand($"SELECT id FROM rooms.rooms WHERE id='{room:D}' FOR UPDATE",lockConnection,lockTx))await hold.ExecuteNonQueryAsync();
                var waiting=Send(staff[0],clockDate,shortlyExpiring,Guid.NewGuid());await WaitBlocked();await Task.Delay(1500);await lockTx.CommitAsync();
                var expired=await waiting;Assert.Equal(409,expired.Status);Assert.True(expired.HasNewQuote);
            }
            var expireDate=start.AddDays(76);var oldId=Guid.NewGuid();
            await Scalar($"""
                INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
                VALUES('{oldId:D}','EXPIRED-DEMAND','{room:D}',NULL,'{staff[0].Id:D}','PRESENCIAL','PENDIENTE',daterange('{expireDate:yyyy-MM-dd}','{expireDate.AddDays(2):yyyy-MM-dd}','[)'),2,240,'PEN','http-fixture',2,statement_timestamp()-interval '15 minutes',statement_timestamp(),1);
                INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) SELECT id,room_id,period,status FROM reservations.reservations WHERE id='{oldId:D}';
                INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at) VALUES(gen_random_uuid(),'{oldId:D}',1,NULL,'PENDIENTE',clock_timestamp()-interval '15 minutes');
                """);
            var freshQuote=await Quote(staff[0],expireDate);Assert.Equal(201,(await Send(staff[0],expireDate,freshQuote,Guid.NewGuid())).Status);
            Assert.Equal("EXPIRADA",await Scalar($"SELECT status FROM reservations.reservations WHERE id='{oldId:D}'"));
            Assert.Equal(1L,await Scalar($"SELECT count(*) FROM reservations.outbox_events WHERE resource_id='{oldId:D}' AND type='ReservationExpired'"));
            await NotificationsProducerChecks.DeliverReservationEventsAsync(app,db,oldId,staff[0].Id);
            var rollbackDate=start.AddDays(80);var rollbackQuote=await Quote(staff[0],rollbackDate);var rollbackKey=Guid.NewGuid();
            var before=await Scalar("SELECT count(*) FROM reservations.reservations");
            var beforeAllocations=await Scalar("SELECT count(*) FROM reservations.room_allocations");
            var beforeNights=await Scalar("SELECT count(*) FROM reservations.price_nights");
            var beforeHistory=await Scalar("SELECT count(*) FROM reservations.reservation_history");
            await Scalar("CREATE FUNCTION reporting.fail_reservation_test() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'synthetic'; END $$; CREATE TRIGGER fail_reservation_test BEFORE INSERT ON reporting.audit_entries FOR EACH ROW EXECUTE FUNCTION reporting.fail_reservation_test()");
            Assert.Equal(503,(await Send(staff[0],rollbackDate,rollbackQuote,rollbackKey)).Status);
            Assert.Equal(before,await Scalar("SELECT count(*) FROM reservations.reservations"));
            Assert.Equal(beforeAllocations,await Scalar("SELECT count(*) FROM reservations.room_allocations"));
            Assert.Equal(beforeNights,await Scalar("SELECT count(*) FROM reservations.price_nights"));
            Assert.Equal(beforeHistory,await Scalar("SELECT count(*) FROM reservations.reservation_history"));
            Assert.Equal(0L,await Scalar($"SELECT count(*) FROM identity.idempotency_records WHERE key='{rollbackKey:D}'"));
            await Scalar("DROP TRIGGER fail_reservation_test ON reporting.audit_entries");
            Assert.Equal(201,(await Send(staff[0],rollbackDate,rollbackQuote,rollbackKey)).Status);
            Assert.Equal(409,(await Send(staff[0],webDate,await Quote(staff[0],webDate),Guid.NewGuid())).Status);
            var alternative=Guid.NewGuid();
            await Scalar($"INSERT INTO rooms.rooms(id,number,normalized_number,type_id,capacity,active,published,occupancy,cleaning,version) VALUES('{alternative:D}','B','B','{type:D}',3,true,false,'LIBRE','LIMPIA',1)");
            var alternativeQuote=await Quote(staff[0],webDate,alternative);
            Assert.Equal(201,(await Send(staff[0],webDate,alternativeQuote,Guid.NewGuid(),selectedRoom:alternative)).Status);
            Assert.Equal(0L,await Scalar("SELECT count(*) FROM reservations.room_allocations a JOIN reservations.room_allocations b ON a.room_id=b.room_id AND a.reservation_id<b.reservation_id AND a.active AND b.active AND a.period && b.period"));
        }
        finally {foreach(var actor in clients)actor.Client.Dispose();await app.StopAsync();await app.DisposeAsync();mediaDirectory.Delete(true);}
    }
}
