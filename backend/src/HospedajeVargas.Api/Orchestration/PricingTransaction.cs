using Hv.Billing.Contracts;
using Hv.BuildingBlocks.Transactions;
using Hv.BuildingBlocks.Events;
using Hv.Identity.Contracts;
using Hv.Reporting.Contracts;
using Hv.Rooms.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
namespace HospedajeVargas.Api.Orchestration;
public sealed class PricingTransaction(NpgsqlConnection connection, DbContext[] participants, IIdentityFacade identity, IAuditWriter audit, IRoomsFacade rooms, OutboxStore outbox) : IPricingTransaction
{
    public async Task<T> ExecuteAsync<T>(PricingActor actor,Func<CancellationToken,Task<T>> work,CancellationToken ct)
    {
        if(connection.State!=System.Data.ConnectionState.Open) await connection.OpenAsync(ct);
        T result=default!;
        await SharedUnitOfWork.ExecuteAsync(connection,participants,async token=>
        {
            await identity.LockAccountsAsync([actor.Id],token);
            var account=await identity.GetActiveUserAsync(actor.Id,token);
            if(account is null) throw new PricingFault(401);
            if(account.Role!="ADMIN") throw new PricingFault(403);
            result=await work(token);
        },ct);
        return result;
    }
    public async Task AuditAsync(PricingActor actor,Guid resource,CancellationToken ct)
    {
        var tx=(NpgsqlTransaction)participants[0].Database.CurrentTransaction!.GetDbTransaction();
        var version=await outbox.IncrementProjectionAsync(OutboxProducer.Billing,ProjectionName.Catalog,connection,tx,ct);
        await outbox.AppendAsync(OutboxProducer.Billing,connection,tx,new(Guid.NewGuid(),OutboxEventType.PublicProjectionChanged,
            DateTimeOffset.UtcNow,resource,actor.Correlation,new(Projection:ProjectionName.Catalog,ProjectionVersion:version),[]),ct);
        await audit.AppendSuccessAsync(new(actor.Id,AuditRole.ADMIN,AuditAction.RESOURCE_CHANGED,resource,actor.Correlation),ct);
    }
    public async Task RequireTypeAsync(Guid typeId,CancellationToken ct)
    {
        try {await rooms.LockTypesAsync([typeId],ct);}
        catch(InventoryException e) when(e.Status==409) {throw new PricingFault(404);}
        for(var page=1;;page++)
        {
            var result=await rooms.TypesAsync(new(page,50,null,null),ct);
            if(result.Items.Any(x=>x.Id==typeId)) return;
            if((long)page*50>=result.Total) throw new PricingFault(404);
        }
    }
}
