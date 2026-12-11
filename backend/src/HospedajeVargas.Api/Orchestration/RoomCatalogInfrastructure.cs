using System.Data;
using Hv.Billing.Contracts;
using Hv.BuildingBlocks.Events;
using Hv.BuildingBlocks.Transactions;
using Hv.Identity.Contracts;
using Hv.Reporting.Contracts;
using Hv.Rooms.Application;
using Hv.Rooms.Contracts;
using Hv.Website.Application;
using Hv.Website.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
namespace HospedajeVargas.Api.Orchestration;
public sealed class RoomCatalogMedia(ICoverStore files) : IRoomMediaStore
{
    public async Task<PreparedRoomPhoto> PrepareAsync(Stream file,CancellationToken ct)
    {
        try {var p=await files.PrepareAsync(file,ct);return new(p.Id,p.Bytes,p.Sha256,p.Width,p.Height);}
        catch(ContentFault e){throw new InventoryException(e.Status);}
    }
    public async Task PublishAsync(PreparedRoomPhoto p,CancellationToken ct)
    {
        try {await files.PublishAsync(new(p.Id,p.Bytes,p.Sha256,p.Width,p.Height),ct);}
        catch(ContentFault e){throw new InventoryException(e.Status);}
    }
    public RoomMedia Open(Guid id)
    {
        try {var f=files.Open(id);return new(f.Bytes,f.ContentType);}
        catch(ContentFault e){throw new InventoryException(e.Status);}
    }
}
public sealed class RoomCatalogTransaction(NpgsqlConnection connection,DbContext[] contexts,IIdentityFacade identity,
    IRoomsFacade rooms,IPricingFacade prices,IAuditWriter audit,OutboxStore outbox) : ICatalogTransaction
{
    public async Task<T> WriteAsync<T>(InventoryActor actor,Func<CancellationToken,Task<T>> work,CancellationToken ct)
    {
        if(connection.State!=ConnectionState.Open) await connection.OpenAsync(ct);
        T result=default!;
        await SharedUnitOfWork.ExecuteAsync(connection,contexts,async t=>
        {
            await identity.LockAccountsAsync([actor.Id],t);
            var account=await identity.GetActiveUserAsync(actor.Id,t);
            if(account is null) throw new InventoryException(401);
            if(account.Role!="ADMIN") throw new InventoryException(403);
            result=await work(t);
        },ct);
        return result;
    }
    public async Task<T> ReadAsync<T>(Func<CancellationToken,Task<T>> work,CancellationToken ct)
    {
        if(connection.State!=ConnectionState.Open) await connection.OpenAsync(ct);
        await using var transaction=await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead,ct);
        try
        {
            foreach(var context in contexts) await context.Database.UseTransactionAsync(transaction,ct);
            var result=await work(ct);await transaction.CommitAsync(ct);return result;
        }
        catch {await transaction.RollbackAsync(CancellationToken.None);throw;}
        finally {foreach(var context in contexts) await context.Database.UseTransactionAsync(null,CancellationToken.None);}
    }
    public Task LockRoomAsync(Guid id,CancellationToken ct)=>rooms.LockInventoryAsync([id],ct);
    public async Task<decimal?> ReferencePriceAsync(Guid type,CancellationToken ct)
    {
        var result=await prices.BaseRatesAsync(new(1,1,type,null),ct);return result.Items.SingleOrDefault()?.Amount;
    }
    public async Task ChangedAsync(InventoryActor actor,Guid room,CancellationToken ct)
    {
        var transaction=(NpgsqlTransaction)contexts[0].Database.CurrentTransaction!.GetDbTransaction();
        var version=await outbox.IncrementProjectionAsync(OutboxProducer.Rooms,ProjectionName.Catalog,connection,transaction,ct);
        await outbox.AppendAsync(OutboxProducer.Rooms,connection,transaction,new(Guid.NewGuid(),OutboxEventType.PublicProjectionChanged,
            DateTimeOffset.UtcNow,room,actor.Correlation,new(Projection:ProjectionName.Catalog,ProjectionVersion:version),[]),ct);
        await audit.AppendSuccessAsync(new(actor.Id,AuditRole.ADMIN,AuditAction.RESOURCE_CHANGED,room,actor.Correlation),ct);
    }
}
