using Hv.BuildingBlocks.Events;
using Hv.BuildingBlocks.Transactions;
using Hv.Identity.Contracts;
using Hv.Reporting.Contracts;
using Hv.Website.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
namespace HospedajeVargas.Api.Orchestration;

public sealed class WebsiteTransaction(NpgsqlConnection connection, DbContext[] participants, IIdentityFacade identity, IAuditWriter audit, OutboxStore outbox) : IWebsiteTransaction
{
    public async Task<T> WriteAsync<T>(Editor actor, Func<CancellationToken, Task<T>> work, CancellationToken ct)
    {
        if (connection.State != System.Data.ConnectionState.Open) await connection.OpenAsync(ct);
        T result = default!;
        await SharedUnitOfWork.ExecuteAsync(connection, participants, async t =>
        {
            await identity.LockAccountsAsync([actor.Id], t);
            var account = await identity.GetActiveUserAsync(actor.Id, t);
            if (account is null) throw new ContentFault(401);
            if (account.Role != "ADMIN") throw new ContentFault(403);
            result = await work(t);
        }, ct);
        return result;
    }
    public async Task ChangedAsync(Editor actor, Guid resource, bool services, CancellationToken ct)
    {
        var transaction = (NpgsqlTransaction)participants[0].Database.CurrentTransaction!.GetDbTransaction();
        async Task Increment(ProjectionName name)
        {
            var version = await outbox.IncrementProjectionAsync(OutboxProducer.Website, name, connection, transaction, ct);
            await outbox.AppendAsync(OutboxProducer.Website, connection, transaction, new(Guid.NewGuid(), OutboxEventType.PublicProjectionChanged,
                DateTimeOffset.UtcNow, resource, actor.Correlation, new(Projection: name, ProjectionVersion: version), []), ct);
        }
        await Increment(ProjectionName.Website);
        if (services) await Increment(ProjectionName.Services);
        await audit.AppendSuccessAsync(new(actor.Id, AuditRole.ADMIN, AuditAction.RESOURCE_CHANGED, resource, actor.Correlation), ct);
    }
}
