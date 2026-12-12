using Hv.BuildingBlocks.Time;
using Hv.Reporting.Contracts;
using Hv.Reporting.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hv.Reporting.Infrastructure;

public sealed class AuditWriter(ReportingDbContext context, IClock clock, ILogger<AuditWriter> logger) : IAuditPersistence
{
    public async Task AppendSuccessAsync(AuditFacts facts, CancellationToken cancellationToken = default)
    {
        if (context.Database.CurrentTransaction is null)
            throw new InvalidOperationException("La auditoría de éxito requiere una transacción compartida activa.");
        context.AuditEntries.Add(Create(facts, AuditOutcome.SUCCESS));
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> AppendRejectionAsync(AuditFacts facts, CancellationToken cancellationToken = default)
    {
        if (context.Database.CurrentTransaction is not null)
            throw new InvalidOperationException("El rechazo requiere una transacción independiente.");
        var entry = Create(facts, AuditOutcome.REJECTED);
        try
        {
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            context.AuditEntries.Add(entry);
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            context.Entry(entry).State = EntityState.Detached;
            logger.LogWarning("No se pudo registrar auditoría de rechazo; correlación {CorrelationId}", facts.CorrelationId);
            return false;
        }
    }

    private AuditEntry Create(AuditFacts facts, AuditOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (!Enum.IsDefined(facts.Role) || !Enum.IsDefined(facts.Action) || facts.CorrelationId == Guid.Empty)
            throw new ArgumentException("Datos de auditoría inválidos.", nameof(facts));
        if (facts.ActorId == Guid.Empty || facts.ResourceId == Guid.Empty)
            throw new ArgumentException("Los identificadores no pueden ser vacíos.", nameof(facts));
        return new AuditEntry { Id = Guid.NewGuid(), ActorId = facts.ActorId, Role = facts.Role.ToString(),
            Action = facts.Action.ToString(), ResourceId = facts.ResourceId, At = clock.UtcNow.ToUniversalTime(),
            Outcome = outcome.ToString(), CorrelationId = facts.CorrelationId.ToString("D") };
    }
}
