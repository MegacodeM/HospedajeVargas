namespace Hv.Reporting.Contracts;

public enum AuditRole { ADMIN, RECEPTIONIST, HOUSEKEEPING, CUSTOMER, SYSTEM, ANONYMOUS }
public enum AuditOutcome { SUCCESS, REJECTED, FAILURE }
public enum AuditAction { AUTHORIZATION_DENIED, VALIDATION_REJECTED, RESOURCE_CHANGED, OPERATION_FAILED }

public sealed record AuditFacts(Guid? ActorId, AuditRole Role, AuditAction Action,
    Guid? ResourceId, Guid CorrelationId);

public interface IAuditWriter
{
    Task AppendSuccessAsync(AuditFacts facts, CancellationToken cancellationToken = default);
    Task<bool> AppendRejectionAsync(AuditFacts facts, CancellationToken cancellationToken = default);
}
