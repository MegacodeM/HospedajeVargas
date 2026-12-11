using Hv.Reservations.Contracts;
namespace Hv.Reservations.Application;
public sealed record AvailabilityCandidate(Guid Id,bool Active,bool Published,int Capacity,string Occupancy,string Cleaning);
public interface IAvailabilityDependencies
{
    Task<AvailabilityPage> SearchSnapshotAsync(AvailabilityRequest request,ReservationActor? actor,CancellationToken ct);
}
public sealed class ReservationAvailability(IAvailabilityDependencies dependencies) : IReservationAvailability
{
    public Task<AvailabilityPage> SearchAsync(AvailabilityRequest request,ReservationActor? actor,CancellationToken ct)
    {
        if(request.Guests is <1 or >100 || request.Page<1 || request.PageSize is <1 or >50 || request.Departure.DayNumber-request.Arrival.DayNumber is <1 or >30)throw new ReservationFault(400);
        if(actor is not null && actor.Role is not ("ADMIN" or "RECEPTIONIST"))throw new ReservationFault(403);
        return dependencies.SearchSnapshotAsync(request,actor,ct);
    }
}
