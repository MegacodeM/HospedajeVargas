using Hv.Website.Contracts;
using Hv.Website.Domain;
namespace Hv.Website.Application;

public sealed record PreparedCover(Guid Id, byte[] Bytes, byte[] Sha256, int Width, int Height)
{
    public string Key => $"website/{Id:D}.png";
}
public interface ICoverStore
{
    Task<PreparedCover> PrepareAsync(Stream file, CancellationToken ct);
    Task PublishAsync(PreparedCover file, CancellationToken ct);
    MediaContent Open(Guid id);
}
public interface IContentStore
{
    Task<IReadOnlyDictionary<string,TimeOnly>> CheckoutTimesAsync(IReadOnlyCollection<string> versions,CancellationToken ct);
    Task<HistoricalCancellationPolicy?> HistoricalCancellationPolicyAsync(string version,CancellationToken ct);
    Task LockPolicyAsync(CancellationToken ct);
    Task<WebsiteView> ReadAsync(bool publishedOnly, CancellationToken ct);
    Task<PolicyView?> PolicyAsync(CancellationToken ct);
    Task<Guid> SiteIdAsync(CancellationToken ct);
    Task<SiteView> GeneralAsync(SiteEdit edit, CancellationToken ct);
    Task<SiteView> CoverAsync(PreparedCover cover, long version, CancellationToken ct);
    Task<ServiceView> CreateAsync(ServiceCreate input, CancellationToken ct);
    Task<ServiceView> ServiceAsync(Guid id, ServiceEdit edit, CancellationToken ct);
    Task<ContactView> ContactAsync(ContactEdit edit, CancellationToken ct);
    Task<PolicyView> AppendAsync(Guid actor, PolicyEdit edit, CancellationToken ct);
    Task<bool> HasMediaAsync(Guid id, CancellationToken ct);
}
public sealed class WebsiteFacade(IContentStore store, ICoverStore media, IWebsiteTransaction tx) : IWebsiteFacade
{
    public Task<IReadOnlyDictionary<string,TimeOnly>> CheckoutTimesAsync(IReadOnlyCollection<string> versions,CancellationToken ct)=>store.CheckoutTimesAsync(versions,ct);
    public Task<HistoricalCancellationPolicy?> HistoricalCancellationPolicyAsync(string version,CancellationToken ct)=>store.HistoricalCancellationPolicyAsync(version,ct);
    public Task LockPolicyAsync(CancellationToken ct)=>store.LockPolicyAsync(ct);
    public Task<WebsiteView> ReadAsync(bool publishedOnly, CancellationToken ct) => store.ReadAsync(publishedOnly, ct);
    public async Task<PolicyView> CurrentPolicyAsync(CancellationToken ct) => await store.PolicyAsync(ct) ?? throw new ContentFault(503);
    public async Task<MediaContent?> OpenCoverAsync(Guid id, CancellationToken ct) => await store.HasMediaAsync(id, ct) ? media.Open(id) : null;
    public Task<SiteView> GeneralAsync(Editor actor, SiteEdit edit, CancellationToken ct)
    {
        ContentRules.Version(edit.Version);
        var valid = edit with { Name = ContentRules.Text(edit.Name, 120), Title = ContentRules.Text(edit.Title, 160), Description = ContentRules.Text(edit.Description, 2000, false) };
        return Change(actor, t => store.GeneralAsync(valid, t), false, ct);
    }
    public async Task<SiteView> CoverAsync(Editor actor, long version, Stream file, CancellationToken ct)
    {
        ContentRules.Version(version);
        var cover = await media.PrepareAsync(file, ct);
        return await tx.WriteAsync(actor, async t =>
        {
            var view = await store.CoverAsync(cover, version, t);
            await tx.ChangedAsync(actor, await store.SiteIdAsync(t), false, t);
            await media.PublishAsync(cover, t);
            return view;
        }, ct);
    }
    public Task<ServiceView> CreateAsync(Editor actor, ServiceCreate input, CancellationToken ct)
    {
        var valid = input with { Name = ContentRules.Text(input.Name, 120), Description = ContentRules.Text(input.Description, 2000, false) };
        return Change(actor, t => store.CreateAsync(valid, t), true, ct);
    }
    public Task<ServiceView> ServiceAsync(Editor actor, Guid id, ServiceEdit edit, CancellationToken ct)
    {
        ContentRules.Version(edit.Version);
        if (id == Guid.Empty || edit is { Name: null, Description: null, Published: null }) throw new ContentFault(400);
        var valid = edit with
        {
            Name = edit.Name is null ? null : ContentRules.Text(edit.Name, 120),
            Description = edit.Description is null ? null : ContentRules.Text(edit.Description, 2000, false)
        };
        return Change(actor, t => store.ServiceAsync(id, valid, t), true, ct);
    }
    public Task<ContactView> ContactAsync(Editor actor, ContactEdit edit, CancellationToken ct)
    {
        ContentRules.Version(edit.Version);
        return Change(actor, t => store.ContactAsync(ContentRules.Contact(edit), t), false, ct);
    }
    public Task<PolicyView> PolicyAsync(Editor actor, PolicyEdit edit, CancellationToken ct)
    {
        ContentRules.Version(edit.Revision);
        return Change(actor, t => store.AppendAsync(actor.Id, edit with { DisplayText = ContentRules.PolicyComplement(edit.DisplayText) }, t), false, ct);
    }
    private Task<T> Change<T>(Editor actor, Func<CancellationToken, Task<T>> work, bool services, CancellationToken ct) =>
        tx.WriteAsync(actor, async token =>
        {
            var result = await work(token);
            var resource = result is ServiceView service ? service.Id : await store.SiteIdAsync(token);
            await tx.ChangedAsync(actor, resource, services, token);
            return result;
        }, ct);
}
