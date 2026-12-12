namespace Hv.Reservations.Contracts;
public sealed record ReservationActor(Guid Id,Guid SessionId,string Role,Guid CorrelationId);
public sealed record ReservationFilter(int Page,int PageSize,string? Status,DateOnly? From,DateOnly? To,string? Code);
public sealed record ReservationView(Guid Id,string Code,Guid RoomId,DateOnly Arrival,DateOnly Departure,int Guests,string Channel,string Status,
    string Total,string Currency,string PolicyVersion,DateTimeOffset ExpiresAt,DateTimeOffset? CheckedInAt,DateTimeOffset? CheckedOutAt,long Version);
public sealed record ReservationNight(DateOnly Date,string Amount,string Kind);
public sealed record ReservationDetail(ReservationView Reservation,IReadOnlyList<ReservationNight> PriceBreakdown);
public sealed record ReservationPage(IReadOnlyList<ReservationView> Items,int Page,int PageSize,int Total);
public interface IReservationsReader
{
    Task<ReservationPage> ListAsync(ReservationActor actor,ReservationFilter filter,CancellationToken ct);
    Task<ReservationDetail> DetailAsync(ReservationActor actor,Guid id,CancellationToken ct);
}
public interface IReservationExpiry { Task<int> ExpireBatchAsync(CancellationToken ct); }
public interface IReservationCommitments { Task<bool> HasActiveAsync(Guid roomId,CancellationToken ct); }
public interface IUpcomingArrivals { Task<IReadOnlyDictionary<Guid,DateOnly>> GetAsync(IReadOnlyCollection<Guid> roomIds,CancellationToken ct); }
public interface IOperationalReservationCommitments
{
    Task<IReadOnlyList<Guid>> OverlappingAsync(Guid roomId,DateOnly start,DateOnly end,DateTimeOffset now,CancellationToken ct);
    Task<IReadOnlyList<Guid>> AffectedAsync(Guid roomId,DateTimeOffset now,CancellationToken ct);
}
public sealed record PayableReservation(Guid Id, Guid RoomId, Guid? OwnerId, Guid RegisteredBy, string Code,
    DateOnly Arrival, DateOnly Departure, int Guests, string Channel, string Status, decimal Total,
    string Currency, string PolicyVersion, DateTimeOffset ExpiresAt, long Version);
public interface IPaymentReservations
{
    Task<Guid?> FindRoomAsync(Guid id, CancellationToken ct);
    Task<PayableReservation?> GetAsync(Guid id, bool forUpdate, CancellationToken ct);
    Task<bool> HasActiveAllocationAsync(Guid id, CancellationToken ct);
    Task ConfirmAsync(PayableReservation reservation, Guid actor, DateTimeOffset now, CancellationToken ct);
    Task CancelAsync(PayableReservation reservation, Guid actor, string reasonCode, string? reason, DateTimeOffset now, CancellationToken ct);
}
public sealed record CancelRequest(bool Confirmed,string? Reason);
public sealed record NoShowRequest(string? Reason);
public sealed record CriticalCancellationRequest(Guid IncidentId,string? Reason);
public sealed record CancellationResult(int Status,ReservationView? Reservation=null,bool Replay=false,string? Code=null);
public interface IReservationCancellation
{
    Task<CancellationResult> CancelAsync(ReservationActor actor,Guid reservationId,Guid key,string operation,bool confirmed,string? reason,Guid? incidentId,CancellationToken ct);
}
public interface ICancellationRules
{
    bool BeforeCheckIn(DateTimeOffset instant,DateOnly arrival,TimeOnly checkIn);
    bool NoShowAllowed(DateTimeOffset instant,DateOnly arrival);
}
public sealed record ReservationContact(string? Email,string? Phone);
public sealed record CreateReservation(Guid RoomId,DateOnly Arrival,DateOnly Departure,int Guests,string QuoteToken,string GuestName,ReservationContact Contact,string? Channel=null,string? ContactName=null);
public sealed record CreateReservationResult(int Status,ReservationView? Reservation=null,bool Replay=false,AvailabilityQuote? NewQuote=null,string? ProblemCode=null);
public interface IReservationsWriter
{
    Task<CreateReservationResult> CreateAsync(ReservationActor actor,Guid key,CreateReservation request,bool staff,CancellationToken ct);
}
// The caller holds the room lock before LockAsync; block writers must take the same room lock.
// Unknown dependencies return null; a caller must never interpret null as available.
public interface IOperationalEligibility
{
    Task LockAsync(Guid roomId,DateOnly arrival,DateOnly departure,CancellationToken ct);
    Task<bool?> AllowsAsync(Guid roomId,DateOnly arrival,DateOnly departure,DateTimeOffset effectiveNow,CancellationToken ct);
}
public sealed record AvailabilityRequest(DateOnly Arrival,DateOnly Departure,int Guests,int Page,int PageSize);
public sealed record AvailabilityPhoto(Guid Id,string Url);
public sealed record AvailabilityNight(DateOnly Date,string Amount,string Kind,Guid RateId,long RateVersion);
public sealed record AvailabilityQuote(Guid RoomId,DateOnly Arrival,DateOnly Departure,int Guests,string Currency,IReadOnlyList<AvailabilityNight> Nights,
    string Total,string PolicyVersion,long PolicyTextRevision,string PolicyText,string QuoteToken);
public sealed record AvailabilityRoom(Guid Id,int Capacity,AvailabilityPhoto? Photo,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] string? Number=null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] Guid? TypeId=null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] string? TypeName=null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] string? Description=null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] bool? Active=null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] bool? Published=null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] string? Occupancy=null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] string? Cleaning=null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] string? Operability=null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] long? Version=null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] string? IndicativeNightPrice=null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] string? Currency=null);
public sealed record AvailabilityItem(AvailabilityRoom Room,AvailabilityQuote Quote);
public sealed record AvailabilityPage(IReadOnlyList<AvailabilityItem> Items,int Page,int PageSize,int Total);
public interface IReservationAvailability
{
    Task<AvailabilityPage> SearchAsync(AvailabilityRequest request,ReservationActor? actor,CancellationToken ct);
}
public sealed class ReservationFault(int status) : Exception { public int Status { get; }=status; }
