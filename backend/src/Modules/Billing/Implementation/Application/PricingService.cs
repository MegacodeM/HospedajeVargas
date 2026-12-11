using System.Globalization;
using System.Text.RegularExpressions;
using Hv.Billing.Contracts;
namespace Hv.Billing.Application;
public interface IPricingStore
{
    bool InTransaction { get; }
    Task<RatePage<BaseRate>> BaseRatesAsync(RateFilter f,CancellationToken ct);
    Task<RatePage<FestiveRate>> FestiveRatesAsync(RateFilter f,CancellationToken ct);
    Task<BaseRate?> BaseAsync(Guid type,CancellationToken ct);
    Task<FestiveRate?> FestiveAsync(Guid id,CancellationToken ct);
    Task LockAsync(Guid type,CancellationToken ct);
    Task RetireBaseAsync(Guid id,CancellationToken ct);
    Task RetireFestiveAsync(Guid id,CancellationToken ct);
    Task InsertBaseAsync(Guid id,Guid type,decimal amount,long version,CancellationToken ct);
    Task InsertFestiveAsync(Guid id,Guid type,DateOnly start,DateOnly end,decimal amount,bool active,long version,CancellationToken ct);
}
public sealed partial class PricingService(IPricingStore store,IPricingTransaction tx) : IPricingFacade
{
    public Task LockRatesAsync(Guid typeId,CancellationToken ct)
    {
        if(typeId==Guid.Empty) throw new PricingFault(400);
        if(!store.InTransaction) throw new InvalidOperationException("Se requiere una transacción compartida.");
        return store.LockAsync(typeId,ct);
    }
    [GeneratedRegex(@"^[0-9]{1,6}\.[0-9]{2}$", RegexOptions.CultureInvariant)] private static partial Regex AmountFormat();
    private static decimal Parse(string? input)
    {
        if(input is null || !AmountFormat().IsMatch(input) || !decimal.TryParse(input,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var value) || value<=0 || value>999999.99m) throw new PricingFault(400);
        return value;
    }
    private static void Period(DateOnly start,DateOnly end) { if(start>=end) throw new PricingFault(400); }
    private static void Filter(RateFilter f) { if(f.Page<1 || f.PageSize is <1 or >50 || f.TypeId==Guid.Empty) throw new PricingFault(400); }
    public Task<RatePage<BaseRate>> BaseRatesAsync(RateFilter f,CancellationToken ct) { Filter(f); return store.BaseRatesAsync(f,ct); }
    public Task<RatePage<FestiveRate>> FestiveRatesAsync(RateFilter f,CancellationToken ct) { Filter(f); return store.FestiveRatesAsync(f,ct); }
    public Task<BaseRate> SetBaseAsync(PricingActor actor,Guid typeId,BaseEdit edit,CancellationToken ct)
    {
        var amount=Parse(edit.Amount); if(typeId==Guid.Empty || edit.ExpectedVersion<0) throw new PricingFault(400);
        return tx.ExecuteAsync(actor,async token=>
        {
            await tx.RequireTypeAsync(typeId,token); await store.LockAsync(typeId,token);
            var old=await store.BaseAsync(typeId,token); if((old?.Version??0)!=edit.ExpectedVersion) throw new PricingFault(409);
            if(old!=null) await store.RetireBaseAsync(old.Id,token);
            var id=Guid.NewGuid(); await store.InsertBaseAsync(id,typeId,amount,edit.ExpectedVersion+1,token);
            await tx.AuditAsync(actor,id,token); return (await store.BaseAsync(typeId,token))!;
        },ct);
    }
    public Task<FestiveRate> CreateFestiveAsync(PricingActor actor,FestiveCreate edit,CancellationToken ct)
    {
        var amount=Parse(edit.Amount); Period(edit.StartDate,edit.EndDate); if(edit.TypeId==Guid.Empty) throw new PricingFault(400);
        return tx.ExecuteAsync(actor,async token=>
        {
            await tx.RequireTypeAsync(edit.TypeId,token); await store.LockAsync(edit.TypeId,token);
            var id=Guid.NewGuid(); await store.InsertFestiveAsync(id,edit.TypeId,edit.StartDate,edit.EndDate,amount,true,1,token);
            await tx.AuditAsync(actor,id,token); return (await store.FestiveAsync(id,token))!;
        },ct);
    }
    public Task<FestiveRate> EditFestiveAsync(PricingActor actor,Guid id,FestiveEdit edit,CancellationToken ct)
    {
        if(id==Guid.Empty || edit.Version<1 || edit is {StartDate:null,EndDate:null,Amount:null,Active:null}) throw new PricingFault(400);
        var amount=edit.Amount==null ? (decimal?)null : Parse(edit.Amount);
        return tx.ExecuteAsync(actor,async token=>
        {
            var old=await store.FestiveAsync(id,token) ?? throw new PricingFault(404); await store.LockAsync(old.TypeId,token);
            old=await store.FestiveAsync(id,token) ?? throw new PricingFault(404); if(old.Version!=edit.Version) throw new PricingFault(409);
            var start=edit.StartDate??old.StartDate; var end=edit.EndDate??old.EndDate; Period(start,end);
            await store.RetireFestiveAsync(id,token); await store.InsertFestiveAsync(id,old.TypeId,start,end,amount??old.Amount,edit.Active??old.Active,edit.Version+1,token);
            await tx.AuditAsync(actor,id,token); return (await store.FestiveAsync(id,token))!;
        },ct);
    }
}
