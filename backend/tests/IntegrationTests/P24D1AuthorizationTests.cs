using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Npgsql;
using SkiaSharp;
using Xunit;
using Xunit.Abstractions;

namespace Hv.IntegrationTests;

public sealed partial class HttpsCsrfTests(ITestOutputHelper testOutput)
{
    private async Task VerifyP24D1(NpgsqlConnection db, SecurityActor anonymous, SecurityActor admin,
        SecurityActor reception, SecurityActor cleaner, SecurityActor customer, SecurityActor foreignCustomer,
        SecurityActor foreignCleaner, string media, int variant)
    {
        SecurityActor[] actors = [admin, reception, cleaner, customer];
        var staff = variant == 0 ? admin : reception;
        var bookingActor = variant switch { 0 => customer, 1 => reception, _ => admin };
        var incidentActor = variant switch { 0 => cleaner, 1 => reception, _ => admin };
        var empty = new { };
        var post = HttpMethod.Post;
        var put = HttpMethod.Put;
        var patch = HttpMethod.Patch;
        async Task<object?> Sql(string query)
        {
            await using var command = new NpgsqlCommand(query, db);
            return await command.ExecuteScalarAsync();
        }
        async Task<Guid> ActorId(SecurityActor actor) =>
            (await actor.Client.GetFromJsonAsync<JsonElement>("auth/me")).GetProperty("id").GetGuid();
        var customerId = await ActorId(customer);
        var workerId = await ActorId(cleaner);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTimeOffset.UtcNow, "America/Lima").DateTime);
        var type = Guid.NewGuid();
        var room = Guid.NewGuid();
        await Sql($"""
            INSERT INTO rooms.room_types(id,name,normalized_name,description,capacity,active,version) VALUES('{type}','Suite','SUITE','Sintética',2,true,1);
            INSERT INTO rooms.rooms(id,number,normalized_number,type_id,capacity,active,published,occupancy,cleaning,version)
              VALUES('{room}','X1','X1','{type}',2,true,false,'LIBRE','LIMPIA',1);
            INSERT INTO website.policies VALUES('p24d1',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp());
            INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('p24d1',1,'Demo','Demo');
            """);
        // Include domain rows, histories, projection versions, event payloads and successful audits.
        // Delivery leases and notification inserts resulting from earlier accepted events are asynchronous.
        var relations = new List<string>();
        await using (var cmd = new NpgsqlCommand("""
            SELECT schemaname||'.'||tablename FROM pg_tables
            WHERE schemaname IN ('rooms','reservations','billing','website')
              AND tablename NOT LIKE '__%migrations' AND tablename <> 'outbox_deliveries'
            ORDER BY 1
            """, db))
        await using (var reader = await cmd.ExecuteReaderAsync())
            while (await reader.ReadAsync()) relations.Add(reader.GetString(0));
        var projections = relations.Select(t => $"SELECT '{t}' AS name,to_jsonb(r)::text AS value FROM {t} r").ToList();
        projections.Add("SELECT 'audit',to_jsonb(r)::text FROM reporting.audit_entries r WHERE outcome='SUCCESS'");
        projections.Add("SELECT 'idempotency',to_jsonb(r)::text FROM identity.idempotency_records r");
        projections.Add("SELECT 'read notification',to_jsonb(r)::text FROM notifications.notifications r WHERE read_at IS NOT NULL");
        var snapshotSql = "SELECT md5(coalesce(string_agg(name || value,'' ORDER BY name,value),'')) FROM (" + string.Join(" UNION ALL ", projections) + ") s";
        async Task<string> Snapshot()
        {
            var files = Directory.Exists(media) ? Directory.GetFiles(media, "*", SearchOption.AllDirectories) : [];
            return await Sql(snapshotSql) + string.Join("|", files.Order().Select(f => f + Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f)))));
        }

        async Task<JsonElement> Call(int ep, SecurityActor actor, HttpMethod method, string path, object body,
            string? token, int expected, bool keyed = false)
        {
            using var request = new HttpRequestMessage(method, path);
            if (method != HttpMethod.Get)
                request.Content = body is Func<HttpContent> factory ? factory() : JsonContent.Create(body);
            if (token != null) request.Headers.Add("X-CSRF-TOKEN", token);
            if (keyed) request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString("D"));
            using var response = await actor.Client.SendAsync(request);
            if (ep == 40 && ReferenceEquals(actor, staff) && token == staff.Token)
            {
                var observedAt = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTimeOffset.UtcNow, "America/Lima");
                testOutput.WriteLine($"EP-40 variant={variant} role={actor.Role} lima={observedAt:O} expected={expected} http={(int)response.StatusCode}");
            }
            Assert.True(expected == (int)response.StatusCode, $"EP-{ep} {actor.Role}: expected {expected}, got {(int)response.StatusCode}");
            var json = await response.Content.ReadAsStringAsync();
            if (expected >= 400)
            {
                if (json.Length > 0)
                {
                    using var error = JsonDocument.Parse(json);
                    foreach (var property in error.RootElement.EnumerateObject())
                        Assert.Contains(property.Name, new[] { "type", "title", "status", "detail", "instance", "code", "traceId", "correlationId", "errors" });
                    Assert.DoesNotContain("@example.test", json);
                }
                return default;
            }
            return JsonSerializer.Deserialize<JsonElement>(json);
        }
        async Task<JsonElement> Mutate(int ep, HttpMethod method, string path, object body, SecurityActor allowed,
            string roles, int status = 200, SecurityActor? foreign = null)
        {
            var keyed = ep is 23 or 24 or 25 or 28 or 29 or 30 or 33 or 34 or 37 or 38 or 39 or 40 or 41 or 49;
            var before = await Snapshot();
            async Task Denied(SecurityActor actor, string? token, int expected)
            {
                await Call(ep, actor, method, path, body, token, expected, keyed);
                Assert.True(before == await Snapshot(), $"EP-{ep} changed persistent state after {expected} for {actor.Role}");
            }
            await Denied(anonymous, anonymous.Token, 401);
            foreach (var actor in actors.Where(a => !roles.Split('|').Contains(a.Role)))
                await Denied(actor, actor.Token, 403);
            await Denied(allowed, null, 400);
            await Denied(allowed, "invalid", 400);
            if (foreign != null) await Denied(foreign, foreign.Token, 404);
            return await Call(ep, allowed, method, path, body, allowed.Token, status, keyed);
        }
        async Task<JsonElement> Read(int ep, string path, SecurityActor authorized, string roles, SecurityActor? foreign = null)
        {
            await Call(ep, anonymous, HttpMethod.Get, path, empty, null, 401);
            foreach (var actor in actors.Where(a => !roles.Split('|').Contains(a.Role)))
                await Call(ep, actor, HttpMethod.Get, path, empty, null, 403);
            if (foreign != null) await Call(ep, foreign, HttpMethod.Get, path, empty, null, 404);
            return await Call(ep, authorized, HttpMethod.Get, path, empty, null, 200);
        }
        using var bitmap = new SKBitmap(4, 4);
        bitmap.Erase(SKColors.Blue);
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, 90);
        Func<HttpContent> Upload(int version) => () =>
        {
            var form = new MultipartFormDataContent();
            form.Add(new ByteArrayContent(png.ToArray()), "file", "test.png");
            form.Add(new StringContent(version.ToString()), "version");
            return form;
        };
        const string A = "ADMIN", S = "ADMIN|RECEPTIONIST", B = "ADMIN|RECEPTIONIST|CUSTOMER", H = "HOUSEKEEPING", all = B + "|HOUSEKEEPING";
        async Task VerifyWebsiteChange(long expectedVersion, string action)
        {
            Assert.Equal(expectedVersion, await Sql("SELECT version FROM website.projection_versions WHERE name='website'"));
            Assert.Equal(1L, await Sql($"""
                SELECT count(*) FROM website.outbox_events e
                JOIN website.outbox_deliveries d ON d.event_id=e.id
                JOIN reporting.audit_entries a ON a.correlation_id=e.correlation_id AND a.resource_id=e.resource_id
                WHERE e.type='PublicProjectionChanged' AND a.outcome='SUCCESS' AND a.role='ADMIN' AND a.action='{action}'
                """));
        }
        await Mutate(60, put, "admin/website/general", new { name = "Demo", title = "Portada", description = "Sintética", version = 1 }, admin, A);
        Assert.Equal(true, await Sql("SELECT title='Portada' AND version=2 FROM website.site_settings"));
        await VerifyWebsiteChange(2, "WEBSITE_GENERAL_UPDATE");
        await Mutate(64, put, "admin/website/contact", new { email = "demo@example.test", locationText = "Lugar sintético", version = 1 }, admin, A);
        Assert.Equal(true, await Sql("SELECT email='demo@example.test' AND version=2 FROM website.contact_info"));
        await VerifyWebsiteChange(3, "WEBSITE_CONTACT_UPDATE");
        await Mutate(61, put, "admin/website/cover", Upload(2), admin, A);
        var service = (await Mutate(62, post, "admin/website/services", new { name = "Desayuno", description = "Sintético", published = false }, admin, A, 201)).GetProperty("id").GetGuid();
        await Mutate(63, patch, $"admin/website/services/{service}", new { published = true, version = 1 }, admin, A);
        await Mutate(65, put, "admin/website/policy-text", new { displayText = "Para más información, comuníquese con el hospedaje.", revision = 1 }, admin, A);
        await Mutate(43, put, $"admin/room-types/{type}/base-rate", new { amount = "100.00", expectedVersion = 0 }, admin, A);
        var rate = (await Mutate(45, post, "admin/rates/festive", new { typeId = type, startDate = today.AddDays(80), endDate = today.AddDays(81), amount = "140.00" }, admin, A, 201)).GetProperty("id").GetGuid();
        await Mutate(46, patch, $"admin/rates/festive/{rate}", new { amount = "150.00", version = 1 }, admin, A);
        await Mutate(15, put, $"admin/rooms/{room}/photo", Upload(1), admin, A);
        await Call(18, anonymous, HttpMethod.Get, $"public/rooms/{room}", empty, null, 404);
        await Mutate(16, put, $"admin/rooms/{room}/publication", new { published = true, version = 2 }, admin, A);
        Assert.Contains(room.ToString(), (await Call(18, anonymous, HttpMethod.Get, $"public/rooms/{room}", empty, null, 200)).GetRawText());
        async Task<Guid> Book(int offset, bool onsite)
        {
            var actor = onsite ? staff : customer;
            var arrival = today.AddDays(offset);
            var departure = arrival.AddDays(1);
            var prefix = onsite ? "operations" : "public";
            var quote = await actor.Client.GetFromJsonAsync<JsonElement>($"{prefix}/quote?roomId={room}&arrival={arrival:yyyy-MM-dd}&departure={departure:yyyy-MM-dd}&guests=1");
            var quoteToken = quote.GetProperty("quoteToken").GetString();
            var contact = new { email = "guest@example.test" };
            object body = onsite ? new { roomId = room, arrival, departure, guests = 1, quoteToken, contact, guestName = "Demo", channel = "PRESENCIAL", contactName = "Demo" } :
                new { roomId = room, arrival, departure, guests = 1, quoteToken, contact, guestName = "Demo" };
            return (await Mutate(onsite ? 34 : 33, post, onsite ? "operations/reservations" : "reservations", body, actor, onsite ? S : "CUSTOMER", 201)).GetProperty("id").GetGuid();
        }
        var own = await Book(16, false);
        Assert.Equal(customerId, await Sql($"SELECT owner_id FROM reservations.reservations WHERE id='{own}'"));
        var other = await Book(22, true);
        var pay = (await Mutate(49, post, $"reservations/{own}/payments", new { scenario = "STANDARD_DEMO" }, bookingActor, B, 201, foreignCustomer)).GetProperty("payment").GetProperty("id").GetGuid();
        Assert.Contains(own.ToString(), (await Read(35, "reservations", customer, B)).GetRawText());
        Assert.DoesNotContain(other.ToString(), (await customer.Client.GetStringAsync("reservations")));
        Assert.DoesNotContain(own.ToString(), await foreignCustomer.Client.GetStringAsync("reservations"));
        var staffList = (await Read(35, "reservations", staff, B)).GetRawText();
        Assert.Contains(own.ToString(), staffList);
        Assert.Contains(other.ToString(), staffList);
        foreach (var actor in new[] { customer, admin, reception })
        {
            Assert.Equal(own, (await Read(36, $"reservations/{own}", actor, B, foreignCustomer)).GetProperty("id").GetGuid());
            Assert.Contains(pay.ToString(), (await Read(50, $"reservations/{own}/payments", actor, B, foreignCustomer)).GetRawText());
            Assert.Contains(pay.ToString(), (await Read(51, $"reservations/{own}/payments/{pay}", actor, B, foreignCustomer)).GetRawText());
        }
        await Call(51, staff, HttpMethod.Get, $"reservations/{other}/payments/{pay}", empty, null, 404);
        await Mutate(37, post, $"reservations/{own}/cancel", new { confirmed = true, reason = "Sintético" }, bookingActor, B, foreign: foreignCustomer);
        var maintenance = (await Mutate(28, post, $"admin/rooms/{room}/maintenance", new { startDate = today.AddDays(60), endDate = today.AddDays(61), reason = "Inspección" }, admin, A, 201)).GetProperty("id").GetGuid();
        Assert.Contains(maintenance.ToString(), (await Read(27, $"admin/rooms/{room}/blocks", admin, A)).GetRawText());
        var verified = new { verified = true, reason = "Inspección" };
        await Mutate(30, post, $"admin/maintenance/{maintenance}/close", verified, admin, A);
        // Before opening time an authorized check-in must reach the business rule and return 409.
        var current = await Book(0, false);
        await Call(49, customer, post, $"reservations/{current}/payments", new { scenario = "STANDARD_DEMO" }, customer.Token, 201, true);
        var afterOpening = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTimeOffset.UtcNow, "America/Lima").Hour >= 14;
        await Mutate(40, post, $"operations/reservations/{current}/check-in", new { identityVerified = true }, staff, S, afterOpening ? 200 : 409);
        if (afterOpening)
        {
            var staffId = await ActorId(staff);
            var openStays = await Sql($"""
                SELECT count(*) FROM reservations.stays s
                JOIN reservations.reservations r ON r.id=s.reservation_id
                WHERE r.id='{current}' AND r.status='CHECK_IN' AND s.checked_in_by='{staffId}'
                    AND s.checked_out_at IS NULL
                """);
            Assert.Equal(1L, (long)openStays!);
            testOutput.WriteLine($"EP-40 role={staff.Role} reservation=CHECK_IN openStaysForActor=1");
        }
        else
        {
            // Prepare an occupied room for the independent checkout and housekeeping cases.
            var operatorId = await ActorId(staff);
            await Sql($"""
                INSERT INTO reservations.stays(id,reservation_id,room_id,checked_in_at,checked_in_by)
                  VALUES(gen_random_uuid(),'{current}','{room}',clock_timestamp(),'{operatorId}');
                UPDATE reservations.reservations SET status='CHECK_IN',version=version+1 WHERE id='{current}';
                INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at,actor_id)
                  SELECT gen_random_uuid(),id,version,'CONFIRMADA','CHECK_IN',clock_timestamp(),'{operatorId}' FROM reservations.reservations WHERE id='{current}';
                UPDATE rooms.rooms SET occupancy='OCUPADA',version=version+1 WHERE id='{room}';
                """);
        }
        await Mutate(41, post, $"operations/reservations/{current}/check-out", empty, staff, S);
        var task = (Guid)(await Sql($"SELECT id FROM rooms.cleaning_tasks WHERE room_id='{room}'"))!;
        await Mutate(21, put, $"operations/cleaning-tasks/{task}/assignee", new { assigneeId = workerId, version = 1 }, staff, S);
        Assert.Contains(task.ToString(), (await Read(20, "operations/cleaning-tasks", staff, S)).GetRawText());
        var assigned = (await Read(22, "housekeeping/tasks", cleaner, H)).GetProperty("items").EnumerateArray().Single();
        Assert.Equal(task, assigned.GetProperty("id").GetGuid());
        foreach (var property in assigned.EnumerateObject())
            Assert.Contains(property.Name, new[] { "id", "roomId", "roomNumber", "assigneeId", "status", "startedAt", "completedAt", "nextArrival", "version" });
        Assert.DoesNotContain(task.ToString(), await foreignCleaner.Client.GetStringAsync("housekeeping/tasks"));
        await Mutate(23, post, $"housekeeping/tasks/{task}/start", empty, cleaner, H, foreign: foreignCleaner);
        var incident = (await Mutate(25, post, $"operations/rooms/{room}/incidents", new { taskId = task, severity = "CRITICA", description = "Incidencia sintética" }, incidentActor, S + "|HOUSEKEEPING", 201, foreignCleaner)).GetProperty("id").GetGuid();
        Assert.Contains(incident.ToString(), (await Read(26, "operations/incidents", staff, S)).GetRawText());
        await Mutate(39, post, $"admin/reservations/{other}/critical-cancellation", new { incidentId = incident, reason = "Incidencia sintética" }, admin, A);
        await Mutate(29, post, $"admin/incidents/{incident}/resolve", verified, admin, A);
        await Mutate(24, post, $"housekeeping/tasks/{task}/complete", empty, cleaner, H, foreign: foreignCleaner);

        var past = Guid.NewGuid();
        await Sql($"""
            INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
            SELECT '{past}','{past:N}','{room}','{customerId}','{customerId}','WEB','PENDIENTE',daterange(current_date-5,current_date-4,'[)'),1,100,'PEN','p24d1',2,t,t+interval '15 minutes',1 FROM (SELECT clock_timestamp() t) q;
            INSERT INTO reservations.room_allocations(reservation_id,room_id,period,reservation_status) SELECT id,room_id,period,status FROM reservations.reservations WHERE id='{past}';
            INSERT INTO reservations.reservation_history(id,reservation_id,sequence,from_status,to_status,at) VALUES(gen_random_uuid(),'{past}',1,NULL,'PENDIENTE',clock_timestamp());
            """);
        await Call(49, customer, post, $"reservations/{past}/payments", new { scenario = "STANDARD_DEMO" }, customer.Token, 201, true);
        await Mutate(38, post, $"operations/reservations/{past}/no-show", new { reason = "No llegó" }, staff, S);
        foreach (var recipient in actors)
        {
            var id = Guid.NewGuid();
            var recipientId = await ActorId(recipient);
            await Sql($"INSERT INTO notifications.notifications(id,event_id,recipient_id,kind,resource_id,message,created_at) VALUES('{id}',gen_random_uuid(),'{recipientId}','CLEANING_ASSIGNED','{task}','Prueba',clock_timestamp())");
            Assert.Contains(id.ToString(), (await Read(52, "me/notifications", recipient, all)).GetRawText());
            var otherRecipients = actors.Where(a => a != recipient).Append(foreignCustomer);
            foreach (var otherRecipient in otherRecipients)
            {
                Assert.DoesNotContain(id.ToString(), await otherRecipient.Client.GetStringAsync("me/notifications"));
                var before = await Snapshot();
                await Call(53, otherRecipient, put, $"me/notifications/{id}/read", empty, otherRecipient.Token, 404);
                Assert.Equal(before, await Snapshot());
            }
            await Mutate(53, put, $"me/notifications/{id}/read", empty, recipient, all);
            Assert.Equal(true, await Sql($"SELECT read_at IS NOT NULL FROM notifications.notifications WHERE id='{id}'"));
        }
    }
}
