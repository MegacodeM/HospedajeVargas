namespace Hv.Billing.Contracts;

public sealed record PricingActor(Guid Id, Guid Session, Guid Correlation);
public sealed record BaseRate(Guid Id, Guid TypeId, decimal Amount, DateTimeOffset EffectiveAt, long Version);
public sealed record FestiveRate(Guid Id, Guid TypeId, DateOnly StartDate, DateOnly EndDate, decimal Amount, bool Active, long Version);
public sealed record RatePage<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);
public sealed record RateFilter(int Page, int PageSize, Guid? TypeId, bool? Active);
public sealed record BaseEdit(string Amount, long ExpectedVersion);
public sealed record FestiveCreate(Guid TypeId, DateOnly StartDate, DateOnly EndDate, string Amount);
public sealed record FestiveEdit(long Version, DateOnly? StartDate, DateOnly? EndDate, string? Amount, bool? Active);
public interface IPricingFacade
{
    Task LockRatesAsync(Guid typeId,CancellationToken ct);
    Task<RatePage<BaseRate>> BaseRatesAsync(RateFilter filter, CancellationToken ct);
    Task<RatePage<FestiveRate>> FestiveRatesAsync(RateFilter filter, CancellationToken ct);
    Task<BaseRate> SetBaseAsync(PricingActor actor, Guid typeId, BaseEdit edit, CancellationToken ct);
    Task<FestiveRate> CreateFestiveAsync(PricingActor actor, FestiveCreate edit, CancellationToken ct);
    Task<FestiveRate> EditFestiveAsync(PricingActor actor, Guid id, FestiveEdit edit, CancellationToken ct);
}
public interface IPricingTransaction
{
    Task<T> ExecuteAsync<T>(PricingActor actor, Func<CancellationToken,Task<T>> work, CancellationToken ct);
    Task AuditAsync(PricingActor actor, Guid resource, CancellationToken ct);
    Task RequireTypeAsync(Guid typeId, CancellationToken ct);
}
public sealed class PricingFault(int status) : Exception { public int Status { get; } = status; }
