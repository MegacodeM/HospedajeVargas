using Hv.Website.Application;
using Hv.Website.Contracts;
using Microsoft.EntityFrameworkCore;
using System.Data;
namespace Hv.Website.Infrastructure;

public sealed class ContentStore(ContentDb db) : IContentStore
{
    private sealed record CheckoutPolicyRow(string Version,TimeOnly CheckoutBy);
    public async Task<IReadOnlyDictionary<string,TimeOnly>> CheckoutTimesAsync(IReadOnlyCollection<string> versions,CancellationToken ct)
    {
        if(versions.Count==0)return new Dictionary<string,TimeOnly>();var ids=versions.Distinct().ToArray();
        var rows=await db.Database.SqlQuery<CheckoutPolicyRow>($"""SELECT version AS "Version",check_out_by AS "CheckoutBy" FROM website.policies WHERE version=ANY({ids})""").ToListAsync(ct);
        return rows.ToDictionary(x=>x.Version,x=>x.CheckoutBy,StringComparer.Ordinal);
    }
    public Task<HistoricalCancellationPolicy?> HistoricalCancellationPolicyAsync(string version,CancellationToken ct)=>
        db.Database.SqlQuery<HistoricalCancellationPolicy>($"""SELECT check_in_from AS "CheckInFrom",cancellation_rule AS "Rule" FROM website.policies WHERE version={version}""").SingleOrDefaultAsync(ct);
    public Task LockPolicyAsync(CancellationToken ct)
    {
        if(db.Database.CurrentTransaction is null) throw new InvalidOperationException("Se requiere una transacción compartida.");
        return db.Database.ExecuteSqlRawAsync("SELECT version FROM website.projection_versions WHERE name='website' FOR UPDATE",ct);
    }
    private sealed record SiteRow(string Name, string Title, string Description, bool Demo, Guid? CoverId, long Version);
    private async Task<SiteView> Site(CancellationToken ct)
    {
        var row = await db.Database.SqlQuery<SiteRow>($"""SELECT name AS "Name",title AS "Title",description AS "Description",demo AS "Demo",cover_id AS "CoverId",version AS "Version" FROM website.site_settings""").SingleAsync(ct);
        var cover = row.CoverId is Guid id ? new CoverView(id, $"/media/website/{id:D}.png") : null;
        return new(row.Name, row.Title, row.Description, row.Demo, cover, row.Version);
    }
    private Task<ContactView> Contact(CancellationToken ct) => db.Database.SqlQuery<ContactView>($"""SELECT phone AS "Phone",email AS "Email",location_text AS "LocationText",version AS "Version" FROM website.contact_info""").SingleAsync(ct);
    private IQueryable<ServiceView> Services() => db.Database.SqlQuery<ServiceView>($"""SELECT id AS "Id",name AS "Name",description AS "Description",published AS "Published",version AS "Version" FROM website.services""");
    public Task<PolicyView?> PolicyAsync(CancellationToken ct) => db.Database.SqlQuery<PolicyView>($"""
        SELECT p.version AS "Version",t.display_text AS "DisplayText",to_char(p.check_in_from,'HH24:MI') AS "CheckInFrom",
        to_char(p.check_out_by,'HH24:MI') AS "CheckOutBy",p.hold_minutes::int AS "HoldMinutes",p.cancellation_rule AS "OrdinaryCancellation",t.revision AS "Revision",t.operational_text AS "OperationalText"
        FROM website.policies p JOIN website.policy_texts t ON t.policy_version=p.version WHERE p.active ORDER BY t.revision DESC LIMIT 1
        """).SingleOrDefaultAsync(ct);
    public async Task<WebsiteView> ReadAsync(bool publishedOnly, CancellationToken ct)
    {
        await using var snapshot = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
        var result = new WebsiteView(await Site(ct), await Services().Where(s => !publishedOnly || s.Published).OrderBy(s => s.Id).ToListAsync(ct), await Contact(ct), await PolicyAsync(ct));
        await snapshot.CommitAsync(ct);
        return result;
    }
    public Task<Guid> SiteIdAsync(CancellationToken ct) => db.Database.SqlQuery<Guid>($"""SELECT id AS "Value" FROM website.site_settings""").SingleAsync(ct);
    private static void Check(int rows) { if (rows != 1) throw new ContentFault(409); }
    public async Task<SiteView> GeneralAsync(SiteEdit e, CancellationToken ct)
    {
        Check(await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE website.site_settings SET name={e.Name},title={e.Title},description={e.Description},version=version+1 WHERE version={e.Version}", ct));
        return await Site(ct);
    }
    public async Task<SiteView> CoverAsync(PreparedCover f, long version, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO website.media(id,storage_key,content_type,width,height,byte_size,sha256) VALUES({f.Id},{f.Key},'image/png',{f.Width},{f.Height},{(long)f.Bytes.Length},{f.Sha256})", ct);
        Check(await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE website.site_settings SET cover_id={f.Id},version=version+1 WHERE version={version}", ct));
        return await Site(ct);
    }
    public async Task<ServiceView> CreateAsync(ServiceCreate e, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO website.services(id,name,description,published) VALUES({id},{e.Name},{e.Description},{e.Published})", ct);
        return new(id, e.Name, e.Description, e.Published, 1);
    }
    public async Task<ServiceView> ServiceAsync(Guid id, ServiceEdit e, CancellationToken ct)
    {
        var rows = await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE website.services SET name=COALESCE({e.Name},name),description=COALESCE({e.Description},description),published=COALESCE({e.Published},published),version=version+1 WHERE id={id} AND version={e.Version}", ct);
        if (rows == 0 && !await Services().AnyAsync(s => s.Id == id, ct)) throw new ContentFault(404);
        Check(rows);
        return await Services().SingleAsync(s => s.Id == id, ct);
    }
    public async Task<ContactView> ContactAsync(ContactEdit e, CancellationToken ct)
    {
        Check(await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE website.contact_info SET phone={e.Phone},email={e.Email},location_text={e.LocationText},version=version+1 WHERE version={e.Version}", ct));
        return await Contact(ct);
    }
    public async Task<PolicyView> AppendAsync(Guid actor, PolicyEdit edit, CancellationToken ct)
    {
        // Lock the published projection before reading the active revision; provisioning uses the same order.
        await db.Database.ExecuteSqlRawAsync("SELECT version FROM website.projection_versions WHERE name='website' FOR UPDATE", ct);
        var policy = await PolicyAsync(ct) ?? throw new ContentFault(503);
        if (policy.Revision != edit.Revision) throw new ContentFault(409);
        var operationalText = $"Ingreso desde las {policy.CheckInFrom}; salida hasta las {policy.CheckOutBy}; plazo de reserva pendiente: {policy.HoldMinutes} minutos. " +
            (policy.OrdinaryCancellation == "BEFORE_CHECK_IN_TIME" ? "Cancelación ordinaria antes de la hora de ingreso." : throw new InvalidOperationException("Regla de cancelación no admitida."));
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text,created_by) VALUES({policy.Version},{edit.Revision + 1},{edit.DisplayText},{operationalText},{actor})", ct);
        return policy with { Revision = edit.Revision + 1, DisplayText = edit.DisplayText, OperationalText = operationalText };
    }
    public Task<bool> HasMediaAsync(Guid id, CancellationToken ct) => db.Database.SqlQuery<bool>($"""SELECT EXISTS(SELECT FROM website.media WHERE id={id}) AS "Value" """).SingleAsync(ct);
}
