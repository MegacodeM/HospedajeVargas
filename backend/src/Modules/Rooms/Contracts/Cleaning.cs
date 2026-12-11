namespace Hv.Rooms.Contracts;

public sealed record CleaningActor(Guid Id,Guid SessionId,string Role,Guid CorrelationId);
public sealed record CleaningTaskView(Guid Id,Guid RoomId,string RoomNumber,Guid? AssigneeId,string Status,
    DateTimeOffset? StartedAt,DateTimeOffset? CompletedAt,DateOnly? NextArrival,long Version);
public sealed record CleaningTaskRecord(Guid Id,Guid RoomId,string RoomNumber,Guid? AssigneeId,string Status,
    DateTimeOffset? StartedAt,DateTimeOffset? CompletedAt,DateTimeOffset CreatedAt,long Version);
public sealed record CleaningPage(IReadOnlyList<CleaningTaskView> Items,int Page,int PageSize,int Total);
public sealed record CleaningFilter(int Page,int PageSize,string? Status,Guid? RoomId);
public sealed record AssignCleaning(Guid AssigneeId,long Version);
public sealed record CleaningCommand;
public sealed record CleaningResult(int Status,CleaningTaskView? Task=null,bool Replay=false,string? Code=null);
public interface ICleaningService
{
    Task<CleaningPage> ListAsync(CleaningActor actor,CleaningFilter filter,bool own,CancellationToken ct);
    Task<CleaningResult> AssignAsync(CleaningActor actor,Guid taskId,AssignCleaning input,CancellationToken ct);
    Task<CleaningResult> ExecuteAsync(CleaningActor actor,Guid taskId,Guid key,bool complete,CancellationToken ct);
}
public interface ICleaningStore
{
    Task<Guid?> FindRoomAsync(Guid taskId,CancellationToken ct);
    Task<CleaningTaskRecord?> GetAsync(Guid taskId,bool forUpdate,CancellationToken ct);
    Task<IReadOnlyList<CleaningTaskRecord>> ListAsync(Guid? assignee,string? status,Guid? roomId,CancellationToken ct);
    Task AssignAsync(CleaningTaskRecord task,Guid assignee,Guid actor,DateTimeOffset now,CancellationToken ct);
    Task TransitionAsync(CleaningTaskRecord task,Guid actor,bool complete,DateTimeOffset now,CancellationToken ct);
}
