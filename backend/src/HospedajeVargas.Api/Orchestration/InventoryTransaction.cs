using Hv.BuildingBlocks.Transactions;
using Hv.BuildingBlocks.Events;
using Hv.Identity.Contracts;
using Hv.Reporting.Contracts;
using Hv.Rooms.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace HospedajeVargas.Api.Orchestration;

public sealed class InventoryTransaction(NpgsqlConnection connection, DbContext[] participants,
    IIdentityFacade identity, IAuditWriter audit, OutboxStore outbox) : IInventoryTransaction
{
    public async Task<T> ExecuteAsync<T>(InventoryActor actor,Func<CancellationToken,Task<T>> work,CancellationToken ct)
    {
        if (connection.State != System.Data.ConnectionState.Open) await connection.OpenAsync(ct);
        T result = default!;
        await SharedUnitOfWork.ExecuteAsync(connection,participants,async token =>
        {
            await identity.LockAccountsAsync([actor.Id],token);
            var account = await identity.GetActiveUserAsync(actor.Id,token);
            if (account is null) throw new InventoryException(401);
            if (account.Role != "ADMIN") throw new InventoryException(403);
            result = await work(token);
        },ct);
        return result;
    }
    public async Task AuditAsync(InventoryActor actor,Guid resource,CancellationToken ct)
    {
        var transaction=(NpgsqlTransaction)participants[0].Database.CurrentTransaction!.GetDbTransaction();
        var version=await outbox.IncrementProjectionAsync(OutboxProducer.Rooms,ProjectionName.Catalog,connection,transaction,ct);
        await outbox.AppendAsync(OutboxProducer.Rooms,connection,transaction,new(Guid.NewGuid(),OutboxEventType.PublicProjectionChanged,
            DateTimeOffset.UtcNow,resource,actor.Correlation,new(Projection:ProjectionName.Catalog,ProjectionVersion:version),[]),ct);
        await audit.AppendSuccessAsync(new(actor.Id,AuditRole.ADMIN,AuditAction.RESOURCE_CHANGED,resource,actor.Correlation),ct);
    }
}
