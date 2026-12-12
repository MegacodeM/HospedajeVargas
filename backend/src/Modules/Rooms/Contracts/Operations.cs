namespace Hv.Rooms.Contracts;

public sealed record OperationalActor(Guid Id,Guid SessionId,string Role,Guid CorrelationId);
public sealed record CreateIncident(Guid? TaskId,string? Severity,string? Description);
public sealed record PlanMaintenance(DateOnly StartDate,DateOnly EndDate,string? Reason);
public sealed record ResolveOperational(bool Verified,string? Reason);
public sealed record IncidentView(Guid Id,Guid RoomId,string Severity,string Description,string Status,DateTimeOffset CreatedAt,Guid? BlockId,long Version);
public sealed record BlockView(Guid Id,Guid RoomId,string Kind,DateOnly StartDate,DateOnly? EndDate,DateTimeOffset? ClosedAt,long Version);
public sealed record IncidentRecord(Guid Id,Guid RoomId,Guid? TaskId,string Severity,string Description,string Status,DateTimeOffset CreatedAt,Guid? BlockId,long Version);
public sealed record OperationalResult(int Status,IncidentView? Incident=null,BlockView? Block=null,bool Replay=false,string? Code=null);
public sealed record OperationalPage<T>(IReadOnlyList<T> Items,int Page,int PageSize,int Total);
public interface IOperationalService
{
    Task<OperationalResult> CreateIncidentAsync(OperationalActor actor,Guid roomId,Guid key,CreateIncident input,CancellationToken ct);
    Task<OperationalResult> PlanAsync(OperationalActor actor,Guid roomId,Guid key,PlanMaintenance input,CancellationToken ct);
    Task<OperationalResult> ResolveAsync(OperationalActor actor,Guid id,Guid key,bool incident,ResolveOperational input,CancellationToken ct);
    Task<OperationalPage<IncidentView>> IncidentsAsync(int page,int size,string? status,Guid? roomId,CancellationToken ct);
    Task<OperationalPage<BlockView>> BlocksAsync(Guid roomId,int page,int size,CancellationToken ct);
}
// Reads occur inside a snapshot or after the shared room lock, as appropriate.
public interface IOperationalStore
{
    Task LockAsync(Guid roomId,CancellationToken ct);
    Task<bool> AllowsAsync(Guid roomId,DateOnly arrival,DateOnly departure,DateTimeOffset now,CancellationToken ct);
    Task<bool> AllowsExistingReservationAsync(Guid reservationId,Guid roomId,DateOnly arrival,DateOnly departure,DateTimeOffset now,CancellationToken ct);
    Task<bool> HasOpenBlocksAsync(Guid roomId,CancellationToken ct);
    Task<string> StateAsync(Guid roomId,DateTimeOffset now,CancellationToken ct);
    Task RecordRoomStateAsync(Guid roomId,DateTimeOffset now,CancellationToken ct);
    Task<Guid?> FindIncidentRoomAsync(Guid id,CancellationToken ct);
    Task<Guid?> FindBlockRoomAsync(Guid id,CancellationToken ct);
    Task<IncidentRecord?> GetIncidentAsync(Guid id,bool forUpdate,CancellationToken ct);
    Task<BlockView?> GetBlockAsync(Guid id,bool forUpdate,CancellationToken ct);
    Task CreateIncidentAsync(Guid id,Guid? blockId,Guid roomId,Guid? taskId,string severity,string description,Guid actor,DateTimeOffset now,CancellationToken ct);
    Task CreatePlanAsync(Guid id,Guid roomId,DateOnly start,DateOnly end,string reason,Guid actor,DateTimeOffset now,CancellationToken ct);
    Task ResolveIncidentAsync(IncidentRecord incident,string reason,Guid actor,DateTimeOffset now,CancellationToken ct);
    Task CloseBlockAsync(BlockView block,string reason,Guid actor,DateTimeOffset now,CancellationToken ct);
    Task RecordImpactsAsync(Guid incidentId,Guid roomId,IReadOnlyCollection<Guid> reservations,CancellationToken ct);
    Task<OperationalPage<IncidentView>> ListIncidentsAsync(int page,int size,string? status,Guid? roomId,CancellationToken ct);
    Task<OperationalPage<BlockView>> ListBlocksAsync(Guid roomId,int page,int size,CancellationToken ct);
}
