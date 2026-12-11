namespace Hv.Rooms.Contracts;

public sealed record StayRoomState(bool Active, string Occupancy, string Cleaning);
public interface IWorkerCleaningTasks
{
    Task<bool> HasOpenTasksAsync(Guid workerId,CancellationToken ct);
}

// Callers hold the inventory lock and use the shared transaction.
public interface IStayRoomOperations
{
    Task<StayRoomState?> GetAsync(Guid roomId, CancellationToken ct);
    Task<bool> HasOpenTaskAsync(Guid roomId, CancellationToken ct);
    Task OccupyAsync(Guid roomId, CancellationToken ct);
    Task ReleaseAsync(Guid roomId, CancellationToken ct);
    Task CreateCleaningTaskAsync(Guid taskId, Guid stayId, Guid roomId, DateTimeOffset now, CancellationToken ct);
}
