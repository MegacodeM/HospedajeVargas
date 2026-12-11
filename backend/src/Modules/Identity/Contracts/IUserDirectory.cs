namespace Hv.Identity.Contracts;

public sealed record DirectoryUser(Guid Id, string Name, string Email, string Role, bool Active, long Version);
public sealed record UserDirectoryPage(IReadOnlyList<DirectoryUser> Items, int Page, int PageSize, int Total);

public interface IUserDirectory
{
    Task<UserDirectoryPage> ListAsync(int page, int pageSize, string? role, bool? active, CancellationToken cancellationToken = default);
}
