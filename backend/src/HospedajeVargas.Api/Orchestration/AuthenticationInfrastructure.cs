using Hv.BuildingBlocks.Transactions;
using Hv.Identity.Contracts;
using Hv.Identity.Infrastructure;
using Hv.Reporting.Contracts;
using Hv.Reporting.Infrastructure;
using Hv.Rooms.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HospedajeVargas.Api.Orchestration;

// Adaptadores de composición: el módulo Identity no conoce la implementación de Reporting.
public sealed class AuthenticationInfrastructure(NpgsqlConnection connection, IdentityDbContext identity,
    ReportingDbContext reporting, IAuditWriter audit, CleaningTaskDb? cleaning = null) : IAuthenticationTransaction, IAuthenticationAudit
{
    public Task ExecuteAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken = default) =>
        SharedUnitOfWork.ExecuteAsync(connection, cleaning is null ? [identity, reporting] : [identity, reporting, cleaning], work, cancellationToken);

    public Task AppendSuccessAsync(AuthenticationAuditFacts facts, CancellationToken cancellationToken = default) =>
        audit.AppendSuccessAsync(Map(facts), cancellationToken);

    public Task<bool> AppendRejectionAsync(AuthenticationAuditFacts facts, CancellationToken cancellationToken = default) =>
        audit.AppendRejectionAsync(Map(facts), cancellationToken);

    private static AuditFacts Map(AuthenticationAuditFacts facts) => new(facts.ActorId,
        Enum.Parse<AuditRole>(facts.Role.ToString()), Enum.Parse<AuditAction>(facts.Action.ToString()), facts.ResourceId, facts.CorrelationId);
}
