namespace Hv.Reporting.Domain;

public sealed class AuditEntry
{
    public Guid Id { get; set; }
    public Guid? ActorId { get; set; }
    public required string Role { get; set; }
    public required string Action { get; set; }
    public Guid? ResourceId { get; set; }
    public DateTimeOffset At { get; set; }
    public required string Outcome { get; set; }
    public required string CorrelationId { get; set; }
}
