namespace Hv.Billing.Contracts;
public sealed record QuoteRequest(Guid RoomId, DateOnly Arrival, DateOnly Departure, int Guests);
public sealed record QuoteNight(DateOnly Date, decimal Amount, string Kind, Guid RateId, long RateVersion);
public sealed record QuoteSnapshot(Guid RoomId, Guid TypeId, DateOnly Arrival, DateOnly Departure, int Guests,
    IReadOnlyList<QuoteNight> Nights, decimal Total, string PolicyVersion, long PolicyTextRevision, string PolicyText,
    string Audience, Guid? StaffId, DateTimeOffset ExpiresAt);
public sealed record Quotation(QuoteSnapshot Snapshot, string Token);
public interface IQuoteFacade
{
    Task<Quotation> QuoteAsync(QuoteRequest request,string audience,Guid? staffId,CancellationToken ct);
    // T10 must call within its coordinated lock/revalidation workflow before accepting the quote.
    Task<QuoteSnapshot> ValidateAsync(string token,QuoteRequest request,string audience,Guid? staffId,CancellationToken ct);
    Task<QuoteSnapshot> ValidateAtAsync(string token,QuoteRequest request,string audience,Guid? staffId,DateTimeOffset effectiveNow,CancellationToken ct);
}
