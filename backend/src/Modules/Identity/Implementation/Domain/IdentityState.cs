namespace Hv.Identity.Domain;

public sealed class UserSession
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset LastSeenAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public long RoleVersion { get; set; }
}

public sealed class LoginThrottle
{
    public byte[] AccountKey { get; set; } = [];
    public DateTimeOffset WindowStart { get; set; }
    public int Failures { get; set; }
    public DateTimeOffset? BlockedUntil { get; set; }
}

public sealed class AdminGuard { public short Id { get; set; } = 1; }

// Infraestructura de idempotencia del host, ubicada en el esquema identity.
public sealed class IdempotencyRecord
{
    public Guid ActorId { get; set; }
    public string OperationId { get; set; } = string.Empty;
    public Guid Key { get; set; }
    public byte[] Fingerprint { get; set; } = [];
    public Guid? ResourceId { get; set; }
    public short? HttpStatus { get; set; }
    public int ResultSchemaVersion { get; set; } = 1;
    public string? ResultSnapshot { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
