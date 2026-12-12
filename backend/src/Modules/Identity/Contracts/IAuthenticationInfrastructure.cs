namespace Hv.Identity.Contracts;

public enum AuthenticationAuditRole { ADMIN, RECEPTIONIST, HOUSEKEEPING, CUSTOMER, SYSTEM, ANONYMOUS }
public enum AuthenticationAuditAction { AUTHORIZATION_DENIED, VALIDATION_REJECTED, RESOURCE_CHANGED, OPERATION_FAILED, IDENTITY_REGISTER, IDENTITY_LOGIN, IDENTITY_LOGOUT, IDENTITY_STAFF_CREATE, IDENTITY_ACCOUNT_UPDATE }
public sealed record AuthenticationAuditFacts(Guid? ActorId, AuthenticationAuditRole Role, AuthenticationAuditAction Action, Guid? ResourceId, Guid CorrelationId);

public interface IAuthenticationAudit
{
    Task AppendSuccessAsync(AuthenticationAuditFacts facts, CancellationToken cancellationToken = default);
    Task<bool> AppendRejectionAsync(AuthenticationAuditFacts facts, CancellationToken cancellationToken = default);
}

public interface IAuthenticationTransaction
{
    Task ExecuteAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken = default);
}
