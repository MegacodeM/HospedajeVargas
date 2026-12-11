using Hv.Reservations.Contracts;
using Hv.Rooms.Contracts;
namespace HospedajeVargas.Api.Orchestration;
public sealed class ReservationInventoryCommitments(IReservationCommitments reservations) : IInventoryCommitments
{
    public async Task<bool?> AllowsChangeAsync(Guid roomId,Guid typeId,int capacity,bool active,CancellationToken ct)
    {
        if(await reservations.HasActiveAsync(roomId,ct)) return false;
        return null; // Stays and cleaning commitments remain unavailable until their modules are implemented.
    }
}
