using Hv.Identity.Contracts;

namespace Hv.Identity.Application;

// El rol y la vigencia siempre proceden de la base, no de la cookie.
public sealed class SessionValidator(IAuthenticationStore store) : ISessionValidator
{
    public async Task<AuthenticatedSession?> ValidateAndTouchAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || sessionId == Guid.Empty) return null;
        if (store.InTransaction) return await ValidateLockedAsync(userId,sessionId,cancellationToken);
        await using var transaction = await store.BeginAsync(cancellationToken);
        var result=await ValidateLockedAsync(userId,sessionId,cancellationToken);
        if(result is null) return null;
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
    private async Task<AuthenticatedSession?> ValidateLockedAsync(Guid userId,Guid sessionId,CancellationToken cancellationToken)
    {
        var user = await store.LockUserReadOnlyAsync(userId, cancellationToken);
        if (user is null || !user.Active) return null;
        var session = await store.LockSessionReadOnlyAsync(sessionId, cancellationToken);
        if (session is null || session.UserId != userId || session.RevokedAt is not null || session.RoleVersion != user.RoleVersion) return null;
        var now = await store.NowAsync(cancellationToken);
        if (now >= session.LastSeenAt.AddMinutes(30) || now >= session.CreatedAt.AddHours(8)) return null;
        var role = await store.GetRoleAsync(userId, cancellationToken);
        if (role is not ("ADMIN" or "RECEPTIONIST" or "HOUSEKEEPING" or "CUSTOMER")) return null;
        if (now > session.LastSeenAt) await store.TouchSessionAsync(sessionId, now, cancellationToken);
        return new AuthenticatedSession(userId, sessionId, role, user.RoleVersion);
    }
}
