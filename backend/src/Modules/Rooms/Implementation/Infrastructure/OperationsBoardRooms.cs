using Hv.Rooms.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hv.Rooms.Infrastructure;

public sealed class OperationsBoardRooms(InventoryDb inventory,CleaningTaskDb cleaning) : IOperationsBoardRooms
{
    private sealed record RoomRow(Guid Id,string Number,Guid TypeId,int Capacity,bool Active,bool Published,string Occupancy,string Cleaning,string Operability,Guid? PhotoId,long Version);
    public async Task<BoardRoomPage> PageAsync(int page,int pageSize,DateTimeOffset asOf,CancellationToken ct)
    {
        var total=await inventory.Database.SqlQuery<int>($"""SELECT count(*)::int AS "Value" FROM rooms.rooms""").SingleAsync(ct);
        var skip=((long)page-1)*pageSize;
        if(skip>=total)return new([],total);
        var rows=await inventory.Database.SqlQuery<RoomRow>($"""
          SELECT r.id AS "Id",r.number AS "Number",r.type_id AS "TypeId",r.capacity AS "Capacity",r.active AS "Active",r.published AS "Published",
            r.occupancy AS "Occupancy",r.cleaning AS "Cleaning",
            CASE WHEN EXISTS(SELECT FROM rooms.operational_blocks b WHERE b.room_id=r.id AND b.kind='CRITICO' AND b.created_at<={asOf} AND (b.closed_at IS NULL OR b.closed_at>{asOf})) THEN 'FUERA_DE_SERVICIO'
                 WHEN EXISTS(SELECT FROM rooms.operational_blocks b WHERE b.room_id=r.id AND b.kind='PLANIFICADO' AND b.created_at<={asOf} AND (b.closed_at IS NULL OR b.closed_at>{asOf}) AND ({asOf} AT TIME ZONE 'America/Lima')::date>=b.start_date AND ({asOf} AT TIME ZONE 'America/Lima')::date<b.end_date) THEN 'MANTENIMIENTO'
                 ELSE 'OPERATIVA' END AS "Operability",r.photo_id AS "PhotoId",r.version AS "Version"
          FROM rooms.rooms r ORDER BY r.normalized_number,r.id LIMIT {pageSize} OFFSET {(int)skip}
          """).ToListAsync(ct);
        return new(rows.Select(x=>new RoomView(x.Id,x.Number,x.TypeId,x.Capacity,x.Active,x.Published,x.Occupancy,x.Cleaning,x.Operability,
            x.PhotoId is Guid id?new RoomPhoto(id,$"/media/rooms/{id:D}.png"):null,x.Version)).ToArray(),total);
    }
    public async Task<BoardRoomDetails> DetailsAsync(IReadOnlyCollection<Guid> roomIds,DateTimeOffset asOf,CancellationToken ct)
    {
        if(roomIds.Count==0)return new([],[],[],[]);var ids=roomIds.ToArray();
        var tasks=await cleaning.Database.SqlQuery<BoardTask>($"""
          SELECT t.id AS "Id",t.room_id AS "RoomId",r.number AS "RoomNumber",t.assigned_to AS "AssigneeId",t.status AS "Status",t.started_at AS "StartedAt",t.completed_at AS "CompletedAt",t.version AS "Version"
          FROM rooms.cleaning_tasks t JOIN rooms.rooms r ON r.id=t.room_id WHERE t.room_id=ANY({ids}) AND t.status IN ('PENDIENTE','EN_LIMPIEZA') ORDER BY t.created_at,t.id
          """).ToListAsync(ct);
        var incidents=await inventory.Database.SqlQuery<IncidentView>($"""
          SELECT id AS "Id",room_id AS "RoomId",severity AS "Severity",description AS "Description",status AS "Status",created_at AS "CreatedAt",block_id AS "BlockId",version AS "Version"
          FROM rooms.incidents WHERE room_id=ANY({ids}) AND status='ABIERTA' AND created_at<={asOf} ORDER BY created_at,id
          """).ToListAsync(ct);
        var impacts=await cleaning.Database.SqlQuery<BoardImpact>($"""
          SELECT a.room_id AS "RoomId",a.reservation_id AS "ReservationId" FROM rooms.incident_reservation_impacts a
          JOIN rooms.incidents i ON i.id=a.incident_id WHERE a.room_id=ANY({ids}) AND i.status='ABIERTA' AND i.severity='CRITICA' AND i.created_at<={asOf}
          """).ToListAsync(ct);
        var blocks=await inventory.Database.SqlQuery<BoardBlock>($"""
          SELECT room_id AS "RoomId",kind AS "Kind",start_date AS "StartDate",end_date AS "EndDate" FROM rooms.operational_blocks
          WHERE room_id=ANY({ids}) AND created_at<={asOf} AND (closed_at IS NULL OR closed_at>{asOf}) ORDER BY room_id,id
          """).ToListAsync(ct);
        return new(tasks,incidents,impacts,blocks);
    }
}
