using Microsoft.AspNetCore.Identity;

namespace Hv.Identity.Domain;

public sealed class HvUser : IdentityUser<Guid>
{
    public string Name { get; set; } = string.Empty;
    public bool Active { get; set; } = true;
    public long RoleVersion { get; set; } = 1;
    public long Version { get; set; } = 1;
    public DateTimeOffset CreatedAt { get; set; }
}
