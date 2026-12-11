namespace Hv.Identity.Contracts;

public sealed record AuthenticatedSession(Guid UserId, Guid SessionId, string Role, long RoleVersion);

public interface ISessionValidator
{
    Task<AuthenticatedSession?> ValidateAndTouchAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default);
}
