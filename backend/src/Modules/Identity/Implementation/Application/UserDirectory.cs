using Hv.Identity.Contracts;

namespace Hv.Identity.Application;

public sealed class UserDirectory(IAuthenticationStore store) : IUserDirectory
{
    public async Task<UserDirectoryPage> ListAsync(int page, int pageSize, string? role, bool? active, CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 50 || (role is not null && role is not ("ADMIN" or "RECEPTIONIST" or "HOUSEKEEPING" or "CUSTOMER")))
            throw new ArgumentOutOfRangeException(nameof(page));
        return await store.ListAsync(page, pageSize, role, active, cancellationToken);
    }
}
