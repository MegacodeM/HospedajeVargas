namespace Hv.Rooms.Contracts;
// Returns null when the future incident module cannot verify an incident.
public interface ICriticalIncidentQuery
{
    Task LockAsync(Guid incidentId,Guid roomId,CancellationToken ct);
    Task<bool?> AffectsAsync(Guid incidentId,Guid roomId,DateOnly arrival,DateOnly departure,DateTimeOffset now,CancellationToken ct);
}

public sealed record CreateRoomType(string Name, string Description, int Capacity);
public sealed record UpdateRoomType(long Version, string? Name, string? Description, int? Capacity, bool? Active);
public sealed record CreateRoom(string Number, Guid TypeId, int Capacity, string InitialCleaning, bool InspectionConfirmed);
public sealed record UpdateRoom(long Version, string? Number, Guid? TypeId, int? Capacity, bool? Active);
public sealed record RoomTypeView(Guid Id, string Name, string Description, int Capacity, bool Active, long Version);
public sealed record RoomView(Guid Id, string Number, Guid TypeId, int Capacity, bool Active, bool Published, string Occupancy, string Cleaning, string Operability, object? Photo, long Version);
public sealed record InventoryPage<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);
public sealed record InventoryFilter(int Page, int PageSize, bool? Active, Guid? TypeId);
public sealed record InventoryActor(Guid Id, Guid Session, Guid Correlation);
public interface IRoomsFacade
{
    // Cooperating writers call this in their shared transaction, after account locks.
    Task LockInventoryAsync(IReadOnlyCollection<Guid> roomIds, CancellationToken ct);
    Task LockTypesAsync(IReadOnlyCollection<Guid> typeIds, CancellationToken ct);
    // Caller must already hold the expected type lock; a changed relationship returns 409.
    Task LockRoomForTypeAsync(Guid roomId,Guid expectedTypeId,CancellationToken ct);
    Task<InventoryPage<RoomTypeView>> TypesAsync(InventoryFilter filter, CancellationToken ct);
    Task<InventoryPage<RoomView>> RoomsAsync(InventoryFilter filter, CancellationToken ct);
    Task<RoomTypeView> CreateAsync(InventoryActor actor, CreateRoomType input, CancellationToken ct);
    Task<RoomTypeView> UpdateAsync(InventoryActor actor, Guid id, UpdateRoomType input, CancellationToken ct);
    Task<RoomView> CreateAsync(InventoryActor actor, CreateRoom input, CancellationToken ct);
    Task<RoomView> UpdateAsync(InventoryActor actor, Guid id, UpdateRoom input, CancellationToken ct);
}
// Called inside the inventory transaction, after locking the type and affected room.
public interface IInventoryCommitments
{
    Task<bool?> AllowsChangeAsync(Guid roomId, Guid typeId, int capacity, bool active, CancellationToken ct);
}
public interface IInventoryTransaction
{
    Task<T> ExecuteAsync<T>(InventoryActor actor, Func<CancellationToken, Task<T>> work, CancellationToken ct);
    Task AuditAsync(InventoryActor actor, Guid resource, CancellationToken ct);
}
public sealed class InventoryException(int status) : Exception { public int Status { get; } = status; }
