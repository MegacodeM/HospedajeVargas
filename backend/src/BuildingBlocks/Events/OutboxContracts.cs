namespace Hv.BuildingBlocks.Events;

public enum OutboxProducer { Rooms, Reservations, Billing, Website }
public enum OutboxConsumer { Notifications, CacheInvalidation }
public enum OutboxEventType { ReservationConfirmed, ReservationCancelled, ReservationExpired, StayCheckedOut, CleaningAssigned, CleaningCompleted, CriticalIncidentOpened, PublicProjectionChanged }
public enum ProjectionName { Catalog, Website, Services, Gallery }
public enum DeliveryError { HANDLER_FAILURE, TEMPORARY_UNAVAILABLE }

// Los contextos de Outbox no deben acumular migraciones sin un snapshot revisado.
public interface IOutboxMigrationContext;

public static class OutboxRouting
{
    public static OutboxConsumer Resolve(OutboxProducer producer, OutboxEventType type) => (producer, type) switch
    {
        (OutboxProducer.Reservations, OutboxEventType.ReservationConfirmed or OutboxEventType.ReservationCancelled or OutboxEventType.ReservationExpired or OutboxEventType.StayCheckedOut) => OutboxConsumer.Notifications,
        (OutboxProducer.Rooms, OutboxEventType.CleaningAssigned or OutboxEventType.CleaningCompleted or OutboxEventType.CriticalIncidentOpened) => OutboxConsumer.Notifications,
        (OutboxProducer.Rooms or OutboxProducer.Billing or OutboxProducer.Website, OutboxEventType.PublicProjectionChanged) => OutboxConsumer.CacheInvalidation,
        _ => throw new ArgumentException("Evento no permitido para el productor.")
    };
}

// Payload acotado: nunca acepta cadenas libres ni datos de huésped.
public sealed record OutboxPayload(Guid? RoomId = null, Guid? AssigneeId = null,
    ProjectionName? Projection = null, long? ProjectionVersion = null);
public sealed record OutboxEnvelope(Guid EventId, OutboxEventType Type, DateTimeOffset OccurredAt,
    Guid ResourceId, Guid CorrelationId, OutboxPayload Payload, IReadOnlyCollection<Guid> RecipientIds);
public sealed record OutboxLease(OutboxProducer Producer, Guid EventId, OutboxConsumer Consumer,
    Guid Token, int Attempts, OutboxEventType Type, Guid ResourceId, Guid CorrelationId, OutboxPayload Payload,
    IReadOnlyCollection<Guid> RecipientIds);

public interface IOutboxConsumer
{
    OutboxConsumer Consumer { get; }
    // El consumidor debe guardar deduplicación y efectos en la misma transacción propia.
    Task ConsumeAsync(OutboxLease delivery, CancellationToken cancellationToken);
}
