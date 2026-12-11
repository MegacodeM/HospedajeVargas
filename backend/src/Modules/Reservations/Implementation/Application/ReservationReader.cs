using Hv.Reservations.Contracts;
namespace Hv.Reservations.Application;
public interface IReservationReadStore
{
    Task<ReservationPage> ListAsync(ReservationActor actor,ReservationFilter filter,CancellationToken ct);
    Task<ReservationDetail?> DetailAsync(ReservationActor actor,Guid id,CancellationToken ct);
}
public sealed class ReservationReader(IReservationReadStore store) : IReservationsReader
{
    private static void Authorize(ReservationActor actor)
    {
        if(actor.Id==Guid.Empty) throw new ReservationFault(401);
        if(actor.Role is not ("ADMIN" or "RECEPTIONIST" or "CUSTOMER")) throw new ReservationFault(403);
    }
    public Task<ReservationPage> ListAsync(ReservationActor actor,ReservationFilter f,CancellationToken ct)
    {
        Authorize(actor);
        if(f.Page<1 || f.PageSize is <1 or >50 || (f.From.HasValue && f.To.HasValue && f.From>=f.To) ||
           (f.Status is not null && f.Status is not ("PENDIENTE" or "CONFIRMADA" or "CHECK_IN" or "CANCELADA" or "EXPIRADA" or "FINALIZADA")) ||
           (f.Code is not null && (f.Code.Length is <1 or >40))) throw new ReservationFault(400);
        return store.ListAsync(actor,f,ct);
    }
    public async Task<ReservationDetail> DetailAsync(ReservationActor actor,Guid id,CancellationToken ct)
    {
        Authorize(actor);if(id==Guid.Empty) throw new ReservationFault(400);
        return await store.DetailAsync(actor,id,ct) ?? throw new ReservationFault(404);
    }
}
