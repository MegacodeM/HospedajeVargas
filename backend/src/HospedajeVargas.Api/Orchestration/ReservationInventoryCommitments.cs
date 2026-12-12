using Hv.Reservations.Contracts;
using Hv.Rooms.Contracts;
namespace HospedajeVargas.Api.Orchestration;
public sealed class ReservationInventoryCommitments(IReservationCommitments reservations, IStayStore stays, IStayRoomOperations roomState,IOperationalStore? operational=null) : IInventoryCommitments
{
    public async Task<bool?> AllowsChangeAsync(Guid roomId,Guid typeId,int capacity,bool active,CancellationToken ct)
    {
        if(await reservations.HasActiveAsync(roomId,ct) || await stays.HasOpenStayAsync(roomId,ct) || await roomState.HasOpenTaskAsync(roomId,ct)) return false;
        return operational is null ? null : !await operational.HasOpenBlocksAsync(roomId,ct);
    }
}
