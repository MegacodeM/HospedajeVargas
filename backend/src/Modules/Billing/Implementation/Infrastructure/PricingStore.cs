using Hv.Billing.Application;
using Hv.Billing.Contracts;
using Microsoft.EntityFrameworkCore;
using Npgsql;
namespace Hv.Billing.Infrastructure;
public sealed class PricingStore(PricingDb db) : IPricingStore, IQuoteRates
{
    public bool InTransaction => db.Database.CurrentTransaction is not null;
    private sealed record NightRate(Guid Id,DateOnly Start,DateOnly End,decimal Amount,long Version);
    public async Task<IReadOnlyList<QuoteNight>> NightsAsync(Guid type,DateOnly arrival,DateOnly departure,CancellationToken ct)
    {
        var baseRate=await BaseAsync(type,ct) ?? throw new PricingFault(503);
        var festive=await db.Database.SqlQuery<NightRate>($"""SELECT id AS "Id",lower(period) AS "Start",upper(period) AS "End",amount AS "Amount",version AS "Version" FROM billing.festive_rates WHERE type_id={type} AND active AND retired_at IS NULL AND period && daterange({arrival},{departure},'[)')""").ToListAsync(ct);
        var nights=new List<QuoteNight>();
        for(var day=arrival;day<departure;day=day.AddDays(1))
        {
            var rate=festive.SingleOrDefault(x=>x.Start<=day && day<x.End);
            nights.Add(rate==null ? new(day,baseRate.Amount,"BASE",baseRate.Id,baseRate.Version) : new(day,rate.Amount,"FESTIVE",rate.Id,rate.Version));
        }
        return nights;
    }
    private IQueryable<BaseRate> BaseQuery() => db.Database.SqlQuery<BaseRate>($"""SELECT id AS "Id",type_id AS "TypeId",amount AS "Amount",effective_at AS "EffectiveAt",version AS "Version" FROM billing.base_rates WHERE retired_at IS NULL""");
    private IQueryable<FestiveRate> FestiveQuery() => db.Database.SqlQuery<FestiveRate>($"""SELECT series_id AS "Id",type_id AS "TypeId",lower(period) AS "StartDate",upper(period) AS "EndDate",amount AS "Amount",active AS "Active",version AS "Version" FROM billing.festive_rates WHERE retired_at IS NULL""");
    public async Task<RatePage<BaseRate>> BaseRatesAsync(RateFilter f,CancellationToken ct)
    {
        var q=BaseQuery().Where(x=>f.TypeId==null || x.TypeId==f.TypeId); var count=await q.CountAsync(ct);
        var skip=((long)f.Page-1)*f.PageSize; var rows=skip>=count ? [] : await q.OrderBy(x=>x.TypeId).Skip((int)skip).Take(f.PageSize).ToListAsync(ct);
        return new(rows,f.Page,f.PageSize,count);
    }
    public async Task<RatePage<FestiveRate>> FestiveRatesAsync(RateFilter f,CancellationToken ct)
    {
        var q=FestiveQuery().Where(x=>(f.TypeId==null || x.TypeId==f.TypeId) && (f.Active==null || x.Active==f.Active)); var count=await q.CountAsync(ct);
        var skip=((long)f.Page-1)*f.PageSize; var rows=skip>=count ? [] : await q.OrderBy(x=>x.StartDate).ThenBy(x=>x.Id).Skip((int)skip).Take(f.PageSize).ToListAsync(ct);
        return new(rows,f.Page,f.PageSize,count);
    }
    public Task<BaseRate?> BaseAsync(Guid type,CancellationToken ct) => BaseQuery().SingleOrDefaultAsync(x=>x.TypeId==type,ct);
    public Task<FestiveRate?> FestiveAsync(Guid id,CancellationToken ct) => FestiveQuery().SingleOrDefaultAsync(x=>x.Id==id,ct);
    public Task LockAsync(Guid id,CancellationToken ct) => db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({id.ToString()}, 70426))",ct);
    public Task RetireBaseAsync(Guid id,CancellationToken ct) => db.Database.ExecuteSqlInterpolatedAsync($"UPDATE billing.base_rates SET retired_at=clock_timestamp() WHERE id={id}",ct);
    public Task RetireFestiveAsync(Guid id,CancellationToken ct) => db.Database.ExecuteSqlInterpolatedAsync($"UPDATE billing.festive_rates SET active=false,retired_at=clock_timestamp() WHERE series_id={id} AND retired_at IS NULL",ct);
    public Task InsertBaseAsync(Guid id,Guid type,decimal amount,long version,CancellationToken ct) => db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO billing.base_rates(id,type_id,amount,version) VALUES({id},{type},{amount},{version})",ct);
    public async Task InsertFestiveAsync(Guid series,Guid type,DateOnly start,DateOnly end,decimal amount,bool active,long version,CancellationToken ct)
    {
        try { await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO billing.festive_rates(id,series_id,type_id,period,amount,active,version) VALUES({Guid.NewGuid()},{series},{type},daterange({start},{end},'[)'),{amount},{active},{version})",ct); }
        catch(PostgresException e) when(e.SqlState=="23P01") { throw new PricingFault(409); }
    }
}
