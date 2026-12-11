using Hv.Billing.Contracts;

namespace Hv.Billing.Application;

public interface IPaymentStore
{
    Task InsertAsync(Guid id, Guid reservationId, decimal amount, string currency, string status, string scenario,
        DateTimeOffset now, Guid actor, CancellationToken ct);
    Task<PaymentPage> ListAsync(Guid reservationId, int page, int pageSize, CancellationToken ct);
    Task<PaymentView?> GetAsync(Guid reservationId, Guid paymentId, CancellationToken ct);
}
