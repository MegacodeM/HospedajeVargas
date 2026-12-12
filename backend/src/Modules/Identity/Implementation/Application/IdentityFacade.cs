using System.ComponentModel.DataAnnotations;
using Hv.Identity.Contracts;
using Hv.Identity.Domain;
using Microsoft.AspNetCore.Identity;

namespace Hv.Identity.Application;

public sealed class IdentityFacade(IAuthenticationStore store, ISessionValidator sessions, IAuthenticationTransaction transaction, IAuthenticationAudit audit, IPasswordHasher<HvUser> hasher, IWorkerTaskQuery workerTasks, AuthenticationService authentication) : IIdentityFacade
{
    public Task<HousekeepingCandidatePage> ListHousekeepingCandidatesAsync(int page,int pageSize,CancellationToken cancellationToken=default) =>
        store.ListHousekeepingCandidatesAsync(page,pageSize,cancellationToken);
    public Task<IReadOnlyList<Guid>> GetOperationalStaffIdsAsync(CancellationToken cancellationToken=default)=>store.GetOperationalStaffIdsAsync(cancellationToken);
    public Task<AuthenticationResult> RegisterAsync(RegisterCustomer input, Guid correlationId, CancellationToken cancellationToken = default) => authentication.RegisterAsync(input, correlationId, cancellationToken);
    public Task<AuthenticationResult> LoginAsync(LoginRequest input, string origin, Guid correlationId, CancellationToken cancellationToken = default) => authentication.LoginAsync(input, origin, correlationId, cancellationToken);
    public Task<DirectoryUser?> GetUserAsync(Guid id, CancellationToken cancellationToken = default) => authentication.GetUserAsync(id, cancellationToken);
    public Task<bool> LogoutAsync(Guid userId, Guid sessionId, string role, Guid correlationId, CancellationToken cancellationToken = default) => authentication.LogoutAsync(userId, sessionId, role, correlationId, cancellationToken);
    public async Task<UserUpdateResult> UpdateUserAsync(Guid actorId, Guid sessionId, Guid targetId, Guid correlationId, UpdateUser input, CancellationToken cancellationToken = default)
    {
        if (targetId == Guid.Empty || input.Version is null or <= 0 || (input.Active is null && input.Role is null) || (input.Role is not null && input.Role is not ("ADMIN" or "RECEPTIONIST" or "HOUSEKEEPING" or "CUSTOMER"))) return new(400);
        var status = 401; DirectoryUser? view = null;
        await store.OpenAsync(cancellationToken);
        await transaction.ExecuteAsync(async ct =>
        {
            await store.LockAdminGuardAsync(ct);
            var accounts = new Dictionary<Guid, HvUser?>();
            foreach (var id in new[] { actorId, targetId }.Distinct().Order()) accounts[id] = await store.LockUserAsync(id, ct);
            var actor = accounts[actorId];
            if (actor is null || !actor.Active) return;
            var session = await store.LockSessionAsync(sessionId, ct);
            var now = await store.NowAsync(ct);
            if (!ValidSession(actor, session, actorId, now)) return;
            if (await store.GetRoleAsync(actorId, ct) != "ADMIN") { status = 403; return; }
            var target = accounts[targetId];
            if (target is null) { status = 404; return; }
            var oldRole = await store.GetRoleAsync(targetId, ct);
            var newRole = input.Role ?? oldRole!; var active = input.Active ?? target.Active;
            if (target.Version != input.Version || (oldRole == "CUSTOMER" && newRole != "CUSTOMER") || (oldRole != "CUSTOMER" && newRole == "CUSTOMER")) { status = 409; return; }
            var changedRole = oldRole != newRole; var changedActive = target.Active != active;
            if (target.Active && oldRole == "ADMIN" && (!active || changedRole) && await store.CountActiveAdminsAsync(ct) <= 1) { status = 409; return; }
            if (oldRole is "HOUSEKEEPING" or "RECEPTIONIST" && ((!active && target.Active) || changedRole))
            {
                var hasTasks = await workerTasks.HasOpenTasksAsync(targetId, ct);
                if (hasTasks is null) { status = 503; return; }
                if (hasTasks.Value) { status = 409; return; }
            }
            if (changedRole) await store.SetRoleAsync(targetId, newRole, ct);
            if (changedRole || changedActive)
            {
                target.Active = active; target.Version++; target.RoleVersion++;
                await store.RevokeSessionsAsync(targetId, ct); await store.SaveAsync(ct);
                await audit.AppendSuccessAsync(new AuthenticationAuditFacts(actorId, AuthenticationAuditRole.ADMIN, AuthenticationAuditAction.IDENTITY_ACCOUNT_UPDATE, targetId, correlationId), ct);
            }
            view = new DirectoryUser(target.Id, target.Name, target.Email!, newRole, target.Active, target.Version); status = 200;
        }, cancellationToken);
        return new(status, view);
    }
    private static bool ValidSession(HvUser actor, UserSession? session, Guid actorId, DateTimeOffset now) => session is not null && session.UserId == actorId && session.RevokedAt is null && session.RoleVersion == actor.RoleVersion && now < session.LastSeenAt.AddMinutes(30) && now < session.CreatedAt.AddHours(8);
    public async Task<StaffCreationResult> CreateStaffAsync(Guid actorId, Guid sessionId, Guid correlationId, CreateStaff input, CancellationToken cancellationToken = default)
    {
        var name = input.Name?.Trim(); var email = input.Email?.Trim();
        if (name is not { Length: > 0 and <= 120 } || email is not { Length: > 0 and <= 254 } || !new EmailAddressAttribute().IsValid(email) || !PasswordLengthValidator.IsValidLength(input.Password) || input.Role is not ("ADMIN" or "RECEPTIONIST" or "HOUSEKEEPING"))
        { await audit.AppendRejectionAsync(new AuthenticationAuditFacts(actorId, AuthenticationAuditRole.ADMIN, AuthenticationAuditAction.VALIDATION_REJECTED, null, correlationId), cancellationToken); return new(400); }
        var normalized = email.Normalize().ToUpperInvariant();
        var user = new HvUser { Id = Guid.NewGuid(), Name = name, Email = email, UserName = email, NormalizedEmail = normalized, NormalizedUserName = normalized, CreatedAt = DateTimeOffset.UtcNow, SecurityStamp = Guid.NewGuid().ToString(), ConcurrencyStamp = Guid.NewGuid().ToString() };
        user.PasswordHash = hasher.HashPassword(user, input.Password!); var status = 401;
        try
        {
            await store.OpenAsync(cancellationToken);
            await transaction.ExecuteAsync(async ct =>
            {
                await store.LockAdminGuardAsync(ct);
                var actor = await store.LockUserAsync(actorId, ct);
                if (actor is null || !actor.Active) return;
                var session = await store.LockSessionAsync(sessionId, ct); var now = await store.NowAsync(ct);
                if (!ValidSession(actor, session, actorId, now)) return;
                if (await store.GetRoleAsync(actorId, ct) != "ADMIN") { status = 403; return; }
                store.AddUser(user, await store.GetRoleIdAsync(input.Role, ct)); await store.SaveAsync(ct);
                await audit.AppendSuccessAsync(new AuthenticationAuditFacts(actorId, AuthenticationAuditRole.ADMIN, AuthenticationAuditAction.IDENTITY_STAFF_CREATE, user.Id, correlationId), ct); status = 201;
            }, cancellationToken);
        }
        catch (DuplicateAccountException)
        { store.Clear(); await audit.AppendRejectionAsync(new AuthenticationAuditFacts(actorId, AuthenticationAuditRole.ADMIN, AuthenticationAuditAction.VALIDATION_REJECTED, null, correlationId), cancellationToken); return new(409); }
        return status == 201 ? new(status, new DirectoryUser(user.Id, user.Name, user.Email!, input.Role!, user.Active, user.Version)) : new(status);
    }
    public Task<IdentityAccount?> GetActiveUserAsync(Guid id, CancellationToken cancellationToken = default) => id == Guid.Empty ? Task.FromResult<IdentityAccount?>(null) : store.GetAccountAsync(id, cancellationToken);
    public async Task<IdentityAccount?> GetEligibleWorkerAsync(Guid id, CancellationToken cancellationToken = default) { var account = await GetActiveUserAsync(id, cancellationToken); return account?.Role == "HOUSEKEEPING" ? account : null; }
    public Task<AuthenticatedSession?> ValidateSessionAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default) => sessions.ValidateAndTouchAsync(userId, sessionId, cancellationToken);
    public async Task LockAccountsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        if (!store.InTransaction) throw new InvalidOperationException("Se requiere una transacción activa.");
        ArgumentNullException.ThrowIfNull(ids);
        if (ids.Any(id => id == Guid.Empty)) throw new ArgumentException("Identificador inválido.", nameof(ids));
        foreach (var id in ids.Distinct().Order()) await store.LockUserAsync(id, cancellationToken);
    }
    public async Task RevokeSessionsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (!store.InTransaction) throw new InvalidOperationException("Se requiere una transacción activa.");
        if (userId == Guid.Empty) throw new ArgumentException("Identificador inválido.", nameof(userId));
        await store.RevokeSessionsAsync(userId, cancellationToken);
    }
}
