using System.Data;
using Hv.Billing.Application;
using Hv.Rooms.Contracts;
using Hv.Website.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
namespace HospedajeVargas.Api.Orchestration;
public sealed class QuoteDependencies(NpgsqlConnection connection,DbContext[] contexts,IRoomsFacade rooms,IWebsiteFacade website) : IQuoteDependencies
{
    public async Task<T> ReadSnapshotAsync<T>(Func<CancellationToken,Task<T>> work,CancellationToken ct)
    {
        var existing=contexts[0].Database.CurrentTransaction?.GetDbTransaction();
        if(existing!=null)
        {
            if(contexts.Any(c=>!ReferenceEquals(c.Database.CurrentTransaction?.GetDbTransaction(),existing))) throw new InvalidOperationException("La revalidación requiere una transacción compartida.");
            return await work(ct);
        }
        if(connection.State!=ConnectionState.Open) await connection.OpenAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead,ct);
        try
        {
            foreach(var context in contexts) await context.Database.UseTransactionAsync(tx,ct);
            var result=await work(ct); await tx.CommitAsync(ct); return result;
        }
        catch { await tx.RollbackAsync(CancellationToken.None); throw; }
        finally {foreach(var context in contexts) await context.Database.UseTransactionAsync(null,CancellationToken.None);}
    }
    public async Task<QuoteRoom?> RoomAsync(Guid id,CancellationToken ct)
    {
        RoomView? room=null;
        for(var page=1;;page++)
        {
            var rows=await rooms.RoomsAsync(new(page,50,null,null),ct); room=rows.Items.FirstOrDefault(x=>x.Id==id);
            if(room!=null || (long)page*50>=rows.Total) break;
        }
        if(room==null) return null;
        for(var page=1;;page++)
        {
            var rows=await rooms.TypesAsync(new(page,50,null,null),ct); var type=rows.Items.FirstOrDefault(x=>x.Id==room.TypeId);
            if(type!=null) return new(room.Id,room.TypeId,Math.Min(room.Capacity,type.Capacity),room.Active && type.Active,room.Published);
            if((long)page*50>=rows.Total) return null;
        }
    }
    public async Task<QuotePolicy?> PolicyAsync(CancellationToken ct)
    {
        try { var p=await website.CurrentPolicyAsync(ct); return new(p.Version,p.Revision,p.OperationalText,p.DisplayText); }
        catch(ContentFault e) when(e.Status==503) { return null; }
    }
}
