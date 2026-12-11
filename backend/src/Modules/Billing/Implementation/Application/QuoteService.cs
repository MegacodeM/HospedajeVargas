using Hv.Billing.Contracts;
using Hv.BuildingBlocks.Time;
namespace Hv.Billing.Application;
public sealed record QuoteRoom(Guid Id,Guid TypeId,int Capacity,bool Active,bool Published);
public sealed record QuotePolicy(string Version,long Revision,string OperationalText,string DisplayText);
public interface IQuoteDependencies
{
    Task<T> ReadSnapshotAsync<T>(Func<CancellationToken,Task<T>> work,CancellationToken ct);
    Task<QuoteRoom?> RoomAsync(Guid id,CancellationToken ct);
    Task<QuotePolicy?> PolicyAsync(CancellationToken ct);
}
public interface IQuoteToken
{
    string Protect(QuoteSnapshot snapshot);
    QuoteSnapshot Unprotect(string token);
}
public interface IQuoteRates { Task<IReadOnlyList<QuoteNight>> NightsAsync(Guid type,DateOnly arrival,DateOnly departure,CancellationToken ct); }
public sealed class QuoteService(IQuoteDependencies dependencies,IQuoteRates rates,IQuoteToken tokens,IClock clock) : IQuoteFacade
{
    public async Task<Quotation> QuoteAsync(QuoteRequest request,string audience,Guid? staffId,CancellationToken ct)
    {
        var snapshot=await Build(request,audience,staffId,ct); return new(snapshot,tokens.Protect(snapshot));
    }
    public Task<QuoteSnapshot> ValidateAsync(string token,QuoteRequest request,string audience,Guid? staffId,CancellationToken ct)=>ValidateAtAsync(token,request,audience,staffId,clock.UtcNow,ct);
    public async Task<QuoteSnapshot> ValidateAtAsync(string token,QuoteRequest request,string audience,Guid? staffId,DateTimeOffset effectiveNow,CancellationToken ct)
    {
        var old=tokens.Unprotect(token); var now=effectiveNow;
        if(now>=old.ExpiresAt || old.Audience!=audience || old.StaffId!=staffId || old.RoomId!=request.RoomId || old.Arrival!=request.Arrival || old.Departure!=request.Departure || old.Guests!=request.Guests) throw new PricingFault(409);
        var current=await Build(request,audience,staffId,ct,effectiveNow);
        if(old.TypeId!=current.TypeId || old.Total!=current.Total || old.PolicyVersion!=current.PolicyVersion || old.PolicyTextRevision!=current.PolicyTextRevision || old.PolicyText!=current.PolicyText || !old.Nights.SequenceEqual(current.Nights)) throw new PricingFault(409);
        return old;
    }
    private Task<QuoteSnapshot> Build(QuoteRequest request,string audience,Guid? staffId,CancellationToken ct,DateTimeOffset? effectiveNow=null)
    {
        if(request.RoomId==Guid.Empty || request.Guests<1 || audience is not ("PUBLIC" or "STAFF") || (audience=="PUBLIC" && staffId!=null) || (audience=="STAFF" && (staffId==null || staffId==Guid.Empty))) throw new PricingFault(400);
        var now=effectiveNow??clock.UtcNow; var lima=TimeZoneInfo.FindSystemTimeZoneById("America/Lima"); var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now,lima).DateTime);
        if(request.Arrival<today || request.Arrival>today.AddDays(365) || request.Departure.DayNumber-request.Arrival.DayNumber is <1 or >30) throw new PricingFault(400);
        return dependencies.ReadSnapshotAsync(async token=>
        {
            var room=await dependencies.RoomAsync(request.RoomId,token);
            if(room is null || !room.Active || (audience=="PUBLIC" && !room.Published)) throw new PricingFault(404);
            if(request.Guests>room.Capacity) throw new PricingFault(400);
            var policy=await dependencies.PolicyAsync(token) ?? throw new PricingFault(503);
            var nights=await rates.NightsAsync(room.TypeId,request.Arrival,request.Departure,token);
            if(nights.Count!=request.Departure.DayNumber-request.Arrival.DayNumber) throw new PricingFault(503);
            var total=nights.Sum(x=>x.Amount);
            return new QuoteSnapshot(room.Id,room.TypeId,request.Arrival,request.Departure,request.Guests,nights,total,policy.Version,policy.Revision,policy.OperationalText+"\n"+policy.DisplayText,audience,staffId,clock.UtcNow.AddMinutes(5));
        },ct);
    }
}
