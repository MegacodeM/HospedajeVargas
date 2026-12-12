namespace Hv.Reservations.Contracts;

// Solo proyecciones mínimas de las habitaciones solicitadas; nunca datos de contacto.
public interface IOperationsBoardReservations
{
    Task<IReadOnlyList<ReservationView>> ForRoomsAsync(IReadOnlyCollection<Guid> roomIds,DateTimeOffset asOf,CancellationToken ct);
}
