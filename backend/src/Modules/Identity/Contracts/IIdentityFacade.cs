namespace Hv.Identity.Contracts;

public sealed record IdentityAccount(Guid Id, string Name, string Role, long RoleVersion);
public sealed record HousekeepingCandidate(Guid Id,string Name);
public sealed record HousekeepingCandidatePage(IReadOnlyList<HousekeepingCandidate> Items,int Page,int PageSize,int Total);
public sealed record CreateStaff(string? Name, string? Email, string? Password, string? Role);
public sealed record StaffCreationResult(int Status, DirectoryUser? User = null);
public sealed record UpdateUser(bool? Active, string? Role, long? Version);
public sealed record UserUpdateResult(int Status, DirectoryUser? User = null);
public sealed record RegisterCustomer(string? Name, string? Email, string? Password);
public sealed record LoginRequest(string? Email, string? Password, string? ReturnPath);
public sealed record AuthenticationResult(int Status, DirectoryUser? User = null, Guid? SessionId = null, string? ReturnPath = null, int? RetryAfter = null, string? ProblemCode = null);

// El proveedor debe consultar bajo la UoW y los locks de cuenta ya adquiridos.
public interface IWorkerTaskQuery
{
    Task<bool?> HasOpenTasksAsync(Guid workerId, CancellationToken cancellationToken = default);
}

public interface IIdentityFacade
{
    Task<HousekeepingCandidatePage> ListHousekeepingCandidatesAsync(int page,int pageSize,CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> GetOperationalStaffIdsAsync(CancellationToken cancellationToken = default);
    Task<IdentityAccount?> GetActiveUserAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IdentityAccount?> GetEligibleWorkerAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AuthenticatedSession?> ValidateSessionAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default);
    Task LockAccountsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
    Task RevokeSessionsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<StaffCreationResult> CreateStaffAsync(Guid actorId, Guid sessionId, Guid correlationId, CreateStaff input, CancellationToken cancellationToken = default);
    Task<UserUpdateResult> UpdateUserAsync(Guid actorId, Guid sessionId, Guid targetId, Guid correlationId, UpdateUser input, CancellationToken cancellationToken = default);
    Task<AuthenticationResult> RegisterAsync(RegisterCustomer input, Guid correlationId, CancellationToken cancellationToken = default);
    Task<AuthenticationResult> LoginAsync(LoginRequest input, string origin, Guid correlationId, CancellationToken cancellationToken = default);
    Task<DirectoryUser?> GetUserAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> LogoutAsync(Guid userId, Guid sessionId, string role, Guid correlationId, CancellationToken cancellationToken = default);
}
