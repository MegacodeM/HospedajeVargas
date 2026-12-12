using Hv.Reservations.Contracts;
using Hv.Rooms.Contracts;

namespace HospedajeVargas.Api.Orchestration;

public sealed class OperationalEligibility(IOperationalStore store) : IOperationalEligibility
{
    public Task LockAsync(Guid roomId,DateOnly arrival,DateOnly departure,CancellationToken ct)=>store.LockAsync(roomId,ct);
    public async Task<bool?> AllowsAsync(Guid roomId,DateOnly arrival,DateOnly departure,DateTimeOffset now,CancellationToken ct)=>
        await store.AllowsAsync(roomId,arrival,departure,now,ct);
}
