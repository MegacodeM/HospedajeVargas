namespace Hv.Rooms.Contracts;

public sealed record BoardConflict(Guid RoomId,string Code);
public sealed record BoardTask(Guid Id,Guid RoomId,string RoomNumber,Guid? AssigneeId,string Status,DateTimeOffset? StartedAt,DateTimeOffset? CompletedAt,long Version);
public sealed record BoardImpact(Guid RoomId,Guid ReservationId);
public sealed record BoardBlock(Guid RoomId,string Kind,DateOnly StartDate,DateOnly? EndDate);
public sealed record BoardRoomPage(IReadOnlyList<RoomView> Rooms,int Total);
public sealed record BoardRoomDetails(IReadOnlyList<BoardTask> Tasks,IReadOnlyList<IncidentView> Incidents,IReadOnlyList<BoardImpact> Impacts,IReadOnlyList<BoardBlock> Blocks);
public interface IOperationsBoardRooms
{
    Task<BoardRoomPage> PageAsync(int page,int pageSize,DateTimeOffset asOf,CancellationToken ct);
    Task<BoardRoomDetails> DetailsAsync(IReadOnlyCollection<Guid> roomIds,DateTimeOffset asOf,CancellationToken ct);
}
