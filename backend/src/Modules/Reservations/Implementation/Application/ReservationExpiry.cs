using Hv.Reservations.Contracts;
namespace Hv.Reservations.Application;
public sealed record DueReservation(Guid Id,Guid RoomId,Guid? OwnerId,Guid RegisteredBy,DateTimeOffset ExpiresAt,long Version);
public interface IExpiryStore
{
    Task<IReadOnlyList<Guid>> FindRoomsAsync(int limit,CancellationToken ct);
    Task<IReadOnlyList<DueReservation>> LockPendingAsync(Guid room,CancellationToken ct);
    Task<DateTimeOffset> EffectiveNowAsync(CancellationToken ct);
    Task ExpireAsync(DueReservation row,DateTimeOffset now,CancellationToken ct);
}
public interface IExpiryCoordinator { Task<int> ExpireRoomAsync(Guid room,CancellationToken ct); }
public sealed class ReservationExpiry(IExpiryStore store,IExpiryCoordinator coordinator) : IReservationExpiry
{
    public async Task<int> ExpireBatchAsync(CancellationToken ct)
    {
        var rooms=await store.FindRoomsAsync(50,ct);var count=0;
        foreach(var room in rooms) count+=await coordinator.ExpireRoomAsync(room,ct);
        return count;
    }
}
