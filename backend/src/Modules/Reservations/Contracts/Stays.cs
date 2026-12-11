namespace Hv.Reservations.Contracts;

public sealed record CheckInRequest(bool IdentityVerified);
public sealed record CheckOutRequest;
public sealed record StayRecord(Guid Id, Guid ReservationId, Guid RoomId, DateTimeOffset CheckedInAt, DateTimeOffset? CheckedOutAt);
public sealed record StayResult(int Status, ReservationView? Reservation = null, Guid? CleaningTaskId = null, bool Replay = false, string? Code = null);
public interface IStayService
{
    Task<StayResult> ExecuteAsync(ReservationActor actor, Guid reservationId, Guid key, bool checkIn, bool identityVerified, CancellationToken ct);
}
public interface IStayClock { Task<DateTimeOffset> EffectiveNowAsync(CancellationToken ct); }
public interface IStayStore
{
    Task<StayRecord?> GetAsync(Guid reservationId, bool forUpdate, CancellationToken ct);
    Task<bool> HasOpenStayAsync(Guid roomId, CancellationToken ct);
    Task CreateAsync(Guid stayId, PayableReservation reservation, Guid actor, DateTimeOffset now, CancellationToken ct);
    Task CloseAsync(StayRecord stay, PayableReservation reservation, Guid actor, DateTimeOffset now, CancellationToken ct);
}
