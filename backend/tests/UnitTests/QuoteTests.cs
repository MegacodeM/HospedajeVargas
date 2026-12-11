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
}
