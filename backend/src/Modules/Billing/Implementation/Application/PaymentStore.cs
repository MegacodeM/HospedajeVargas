using Hv.Billing.Contracts;

namespace Hv.Billing.Application;

public interface IPaymentStore
{
    Task InsertAsync(Guid id, Guid reservationId, decimal amount, string currency, string status, string scenario,
        DateTimeOffset now, Guid actor, CancellationToken ct);
    Task<PaymentPage> ListAsync(Guid reservationId, int page, int pageSize, CancellationToken ct);
    Task<PaymentView?> GetAsync(Guid reservationId, Guid paymentId, CancellationToken ct);
    Task<ApprovedPayment?> LockApprovedAsync(Guid reservationId, CancellationToken ct);
    Task ReverseAsync(ApprovedPayment payment, Guid actor, string reasonCode, DateTimeOffset now, CancellationToken ct);
}
public sealed record ApprovedPayment(Guid Id,Guid ReservationId,decimal Amount,string Currency);
