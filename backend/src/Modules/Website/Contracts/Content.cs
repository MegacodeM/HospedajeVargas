namespace Hv.Website.Contracts;

public sealed record SiteEdit(string Name, string Title, string Description, long Version);
public sealed record ServiceCreate(string Name, string Description, bool Published);
public sealed record ServiceEdit(string? Name, string? Description, bool? Published, long Version);
public sealed record ContactEdit(string? Phone, string? Email, string LocationText, long Version);
public sealed record PolicyEdit(string DisplayText, long Revision);
public sealed record CoverView(Guid Id, string Url);
public sealed record SiteView(string Name, string Title, string Description, bool Demo, CoverView? Cover, long Version);
public sealed record ServiceView(Guid Id, string Name, string Description, bool Published, long Version);
public sealed record ContactView(string? Phone, string? Email, string LocationText, long Version);
public sealed record PolicyView(string Version, string DisplayText, string CheckInFrom, string CheckOutBy, int HoldMinutes, string OrdinaryCancellation, long Revision, string OperationalText);
public sealed record WebsiteView(SiteView Site, IReadOnlyList<ServiceView> Services, ContactView Contact, PolicyView? Policy);
public sealed record Editor(Guid Id, Guid Correlation);
public sealed record MediaContent(Stream Bytes, string ContentType);
public interface IPublicWebsiteReader
{
    Task<WebsiteView> ReadAsync(CancellationToken ct);
}
public sealed record HistoricalCancellationPolicy(TimeOnly CheckInFrom,string Rule);
public interface IWebsiteFacade
{
    Task<IReadOnlyDictionary<string,TimeOnly>> CheckoutTimesAsync(IReadOnlyCollection<string> versions,CancellationToken ct);
    Task<HistoricalCancellationPolicy?> HistoricalCancellationPolicyAsync(string version,CancellationToken ct);
    Task LockPolicyAsync(CancellationToken ct);
    Task<WebsiteView> ReadAsync(bool publishedOnly, CancellationToken ct);
    Task<PolicyView> CurrentPolicyAsync(CancellationToken ct);
    Task<SiteView> GeneralAsync(Editor actor, SiteEdit edit, CancellationToken ct);
    Task<SiteView> CoverAsync(Editor actor, long version, Stream file, CancellationToken ct);
    Task<ServiceView> CreateAsync(Editor actor, ServiceCreate input, CancellationToken ct);
    Task<ServiceView> ServiceAsync(Editor actor, Guid id, ServiceEdit edit, CancellationToken ct);
    Task<ContactView> ContactAsync(Editor actor, ContactEdit edit, CancellationToken ct);
    Task<PolicyView> PolicyAsync(Editor actor, PolicyEdit edit, CancellationToken ct);
    Task<MediaContent?> OpenCoverAsync(Guid id, CancellationToken ct);
}
public interface IWebsiteTransaction
{
    Task<T> WriteAsync<T>(Editor actor, Func<CancellationToken, Task<T>> work, CancellationToken ct);
    Task ChangedAsync(Editor actor, Guid resource, bool services, CancellationToken ct);
}
public sealed class ContentFault(int status) : Exception { public int Status { get; } = status; }
