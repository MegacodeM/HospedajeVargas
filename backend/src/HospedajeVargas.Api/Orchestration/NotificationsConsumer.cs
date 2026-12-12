using Hv.BuildingBlocks.Events;
using Hv.Identity.Contracts;
using Hv.Notifications.Contracts;

namespace HospedajeVargas.Api.Orchestration;

public sealed class NotificationsConsumer(IServiceScopeFactory scopes) : IOutboxConsumer
{
    public OutboxConsumer Consumer => OutboxConsumer.Notifications;
    public async Task ConsumeAsync(OutboxLease delivery, CancellationToken cancellationToken)
    {
        var (kind, message) = delivery.Type switch
        {
            OutboxEventType.ReservationConfirmed => ("RESERVATION_CONFIRMED", "Reserva confirmada (demo)"),
            OutboxEventType.ReservationCancelled => ("RESERVATION_CANCELLED", "Reserva cancelada"),
            OutboxEventType.ReservationExpired => ("RESERVATION_EXPIRED", "Reserva expirada"),
            OutboxEventType.StayCheckedOut => ("STAY_CHECKED_OUT", "Salida registrada"),
            OutboxEventType.CleaningAssigned => ("CLEANING_ASSIGNED", "Tarea de limpieza asignada"),
            OutboxEventType.CleaningCompleted => ("CLEANING_COMPLETED", "Tarea de limpieza finalizada"),
            OutboxEventType.CriticalIncidentOpened => ("CRITICAL_INCIDENT_OPENED", "Incidencia crítica registrada"),
            _ => throw new InvalidOperationException("Evento de notificación no admitido.")
        };
        if (OutboxRouting.Resolve(delivery.Producer, delivery.Type) != Consumer) throw new InvalidOperationException("Productor inválido.");
        await using var scope = scopes.CreateAsyncScope();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityFacade>();
        var recipients = new List<Guid>();
        foreach (var id in delivery.RecipientIds.Distinct())
        {
            var account = await identity.GetActiveUserAsync(id, cancellationToken);
            if (account is null) continue;
            var eligible = delivery.Type switch
            {
                OutboxEventType.CleaningAssigned or OutboxEventType.CleaningCompleted => id == delivery.Payload.AssigneeId && account.Role == "HOUSEKEEPING",
                OutboxEventType.CriticalIncidentOpened => account.Role is "ADMIN" or "RECEPTIONIST",
                _ => account.Role is "CUSTOMER" or "ADMIN" or "RECEPTIONIST"
            };
            if (eligible) recipients.Add(id);
        }
        await scope.ServiceProvider.GetRequiredService<INotificationDelivery>().ConsumeAsync(delivery.EventId, delivery.ResourceId, kind, message, recipients, cancellationToken);
    }
}
