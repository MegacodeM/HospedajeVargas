namespace Hv.Billing.Contracts;

public sealed record PaymentActor(Guid Id, Guid SessionId, string Role, Guid CorrelationId);
public sealed record SimulatePayment(string? Scenario);
public sealed record PaymentReversalView(Guid Id,string Amount,string Currency,DateTimeOffset RecordedAt,string ReasonCode);
public sealed record PaymentView(Guid Id, Guid ReservationId, string Status, string Amount, string Currency,
    DateTimeOffset RecordedAt, PaymentReversalView? Reversal, string Label);
public sealed record PaymentPage(IReadOnlyList<PaymentView> Items, int Page, int PageSize, int Total);
public sealed record PaymentReservation(Guid Id, string Code, Guid RoomId, DateOnly Arrival, DateOnly Departure,
    int Guests, string Channel, string Status, string Total, string Currency, string PolicyVersion,
    DateTimeOffset ExpiresAt, DateTimeOffset? CheckedInAt, DateTimeOffset? CheckedOutAt, long Version);
public sealed record PaymentResult(PaymentView Payment, PaymentReservation Reservation);
public sealed record PaymentResponse(int Status, PaymentResult? Result = null, bool Replay = false, string? Code = null);
public interface IPayments
{
    Task<PaymentResponse> PayAsync(PaymentActor actor, Guid reservationId, Guid key, SimulatePayment input, CancellationToken ct);
    Task<PaymentPage?> ListAsync(PaymentActor actor, Guid reservationId, int page, int pageSize, CancellationToken ct);
    Task<PaymentView?> GetAsync(PaymentActor actor, Guid reservationId, Guid paymentId, CancellationToken ct);
}
