using Hv.Billing.Application;
using Hv.Billing.Contracts;
using Hv.Billing.Infrastructure;
using Hv.BuildingBlocks.Time;
using Microsoft.AspNetCore.DataProtection;
using Xunit;
namespace Hv.UnitTests;
public sealed class QuoteTests
{
    private sealed class Clock : IClock { public DateTimeOffset UtcNow {get;set;}=new(2026,12,11,12,0,0,TimeSpan.Zero); }
    private sealed class Dependencies(Guid room,Guid type) : IQuoteDependencies
    {
        public long Revision=1;
        public Task<T> ReadSnapshotAsync<T>(Func<CancellationToken,Task<T>> work,CancellationToken ct)=>work(ct);
        public Task<QuoteRoom?> RoomAsync(Guid id,CancellationToken ct)=>Task.FromResult<QuoteRoom?>(id==room?new(room,type,2,true,true):null);
        public Task<QuotePolicy?> PolicyAsync(CancellationToken ct)=>Task.FromResult<QuotePolicy?>(new("academic-fixture",Revision,"Condiciones operativas","Gracias por elegir nuestro hospedaje."));
    }
    private sealed class Rates : IQuoteRates
    {
        public Guid RateId=Guid.NewGuid(); public long Version=1;
        public Task<IReadOnlyList<QuoteNight>> NightsAsync(Guid type,DateOnly arrival,DateOnly departure,CancellationToken ct)
        {
            var nights=new List<QuoteNight>(); for(var date=arrival;date<departure;date=date.AddDays(1)) nights.Add(new(date,100m,"BASE",RateId,Version));
            return Task.FromResult<IReadOnlyList<QuoteNight>>(nights);
        }
    }
    private sealed class BoundaryRates : IQuoteRates
    {
        public Task<IReadOnlyList<QuoteNight>> NightsAsync(Guid type,DateOnly arrival,DateOnly departure,CancellationToken ct)
        {
            IReadOnlyList<QuoteNight> nights = [new(arrival, 99.99m, "BASE", Guid.NewGuid(), 1), new(arrival.AddDays(1), 150.01m, "FESTIVA", Guid.NewGuid(), 1)];
            return Task.FromResult(nights);
        }
    }
    [Fact] public async Task Token_rejects_tampering_expiry_and_changes()
    {
        var room=Guid.NewGuid();var type=Guid.NewGuid();var deps=new Dependencies(room,type);var rates=new Rates();var clock=new Clock();
        var tokens=new QuoteToken(new EphemeralDataProtectionProvider());var svc=new QuoteService(deps,rates,tokens,clock);
        var request=new QuoteRequest(room,new(2026,12,12),new(2026,12,14),2);
        var q=await svc.QuoteAsync(request,"PUBLIC",null,default); Assert.Equal(200m,q.Snapshot.Total);
        Assert.Equal(q.Snapshot.Total,(await svc.ValidateAsync(q.Token,request,"PUBLIC",null,default)).Total);
        var altered=q.Token[..20]+(q.Token[20]=='a'?'b':'a')+q.Token[21..];
        Assert.Throws<PricingFault>(()=>tokens.Unprotect(altered));
        deps.Revision++; Assert.Equal(409,(await Assert.ThrowsAsync<PricingFault>(()=>svc.ValidateAsync(q.Token,request,"PUBLIC",null,default))).Status);
        deps.Revision--; rates.Version++; Assert.Equal(409,(await Assert.ThrowsAsync<PricingFault>(()=>svc.ValidateAsync(q.Token,request,"PUBLIC",null,default))).Status);
        rates.Version--; clock.UtcNow=clock.UtcNow.AddMinutes(5); Assert.Equal(409,(await Assert.ThrowsAsync<PricingFault>(()=>svc.ValidateAsync(q.Token,request,"PUBLIC",null,default))).Status);
    }
    [Fact] public async Task Quote_enforces_lima_dates_and_capacity()
    {
        var room=Guid.NewGuid(); var clock=new Clock(); var svc=new QuoteService(new Dependencies(room,Guid.NewGuid()),new Rates(),new QuoteToken(new EphemeralDataProtectionProvider()),clock);
        var today=new DateOnly(2026,12,11);
        foreach(var request in new[] {
            new QuoteRequest(room,today.AddDays(-1),today,1),
            new QuoteRequest(room,today,today.AddDays(31),1),
            new QuoteRequest(room,today.AddDays(366),today.AddDays(367),1),
            new QuoteRequest(room,today,today.AddDays(1),3) })
            Assert.Equal(400,(await Assert.ThrowsAsync<PricingFault>(()=>svc.QuoteAsync(request,"PUBLIC",null,default))).Status);
        Assert.Equal(30,(await svc.QuoteAsync(new(room,today,today.AddDays(30),2),"PUBLIC",null,default)).Snapshot.Nights.Count);
        Assert.Single((await svc.QuoteAsync(new(room,today.AddDays(365),today.AddDays(366),1),"PUBLIC",null,default)).Snapshot.Nights);
    }
    [Fact] public async Task Staff_quote_cannot_be_reused_for_another_actor_or_reservation()
    {
        var room=Guid.NewGuid(); var worker=Guid.NewGuid(); var clock=new Clock();
        var svc=new QuoteService(new Dependencies(room,Guid.NewGuid()),new Rates(),new QuoteToken(new EphemeralDataProtectionProvider()),clock);
        var request=new QuoteRequest(room,new(2026,12,12),new(2026,12,14),1);
        var quote=await svc.QuoteAsync(request,"STAFF",worker,default);
        Assert.Equal(quote.Snapshot.Total,(await svc.ValidateAsync(quote.Token,request,"STAFF",worker,default)).Total);
        var attempts=new (QuoteRequest Request,string Audience,Guid? Worker)[] {
            (request,"STAFF",Guid.NewGuid()), (request,"PUBLIC",null),
            (request with { RoomId=Guid.NewGuid() },"STAFF",worker),
            (request with { Arrival=request.Arrival.AddDays(1) },"STAFF",worker),
            (request with { Departure=request.Departure.AddDays(1) },"STAFF",worker),
            (request with { Guests=2 },"STAFF",worker)
        };
        foreach(var attempt in attempts)
            Assert.Equal(409,(await Assert.ThrowsAsync<PricingFault>(()=>svc.ValidateAsync(quote.Token,attempt.Request,attempt.Audience,attempt.Worker,default))).Status);
    }
    [Fact] public async Task Quote_sums_each_night_with_decimal_precision()
    {
        var room=Guid.NewGuid(); var clock=new Clock();
        var svc=new QuoteService(new Dependencies(room,Guid.NewGuid()),new BoundaryRates(),new QuoteToken(new EphemeralDataProtectionProvider()),clock);
        var quote=await svc.QuoteAsync(new(room,new(2026,12,12),new(2026,12,14),1),"PUBLIC",null,default);
        Assert.Equal(2,quote.Snapshot.Nights.Count);
        Assert.Equal(250.00m,quote.Snapshot.Total);
        Assert.Equal(new[] {99.99m,150.01m},quote.Snapshot.Nights.Select(n=>n.Amount));
    }
}
