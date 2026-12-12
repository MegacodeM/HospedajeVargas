using Hv.Identity.Contracts;
using Hv.Identity.Domain;

namespace Hv.Identity.Application;

public interface IAuthenticationStore
{
    Task<IIdentityLocalTransaction> BeginAsync(CancellationToken ct);
    Task<HvUser?> LockUserReadOnlyAsync(Guid id, CancellationToken ct);
    Task<UserSession?> LockSessionReadOnlyAsync(Guid id, CancellationToken ct);
    Task TouchSessionAsync(Guid id, DateTimeOffset now, CancellationToken ct);
    Task OpenAsync(CancellationToken ct);
    Task<LoginThrottle> LockThrottleAsync(byte[] key, CancellationToken ct);
    Task<HvUser?> LockByEmailAsync(string email, CancellationToken ct);
    Task<HvUser?> LockUserAsync(Guid id, CancellationToken ct);
    Task<UserSession?> LockSessionAsync(Guid id, CancellationToken ct);
    Task<string?> GetRoleAsync(Guid id, CancellationToken ct);
    Task<DirectoryUser?> GetUserAsync(Guid id, CancellationToken ct);
    Task<DateTimeOffset> NowAsync(CancellationToken ct);
    void AddUser(HvUser user, Guid role);
    void AddSession(UserSession session);
    Task SaveAsync(CancellationToken ct);
    void Clear();
    bool InTransaction { get; }
    Task LockAdminGuardAsync(CancellationToken ct);
    Task<int> CountActiveAdminsAsync(CancellationToken ct);
    Task<Guid> GetRoleIdAsync(string role, CancellationToken ct);
    Task SetRoleAsync(Guid userId, string role, CancellationToken ct);
    Task RevokeSessionsAsync(Guid id, CancellationToken ct);
    Task<IdentityAccount?> GetAccountAsync(Guid id, CancellationToken ct);
    Task<bool> AnyAdminAsync(CancellationToken ct);
    Task<UserDirectoryPage> ListAsync(int page, int pageSize, string? role, bool? active, CancellationToken ct);
    Task<HousekeepingCandidatePage> ListHousekeepingCandidatesAsync(int page,int pageSize,CancellationToken ct);
    Task<IReadOnlyList<Guid>> GetOperationalStaffIdsAsync(CancellationToken ct);
}

public interface IIdentityLocalTransaction : IAsyncDisposable { Task CommitAsync(CancellationToken ct); }

public sealed class DuplicateAccountException(Exception inner) : Exception("Cuenta duplicada", inner);
