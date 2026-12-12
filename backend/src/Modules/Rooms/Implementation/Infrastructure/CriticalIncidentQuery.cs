using Hv.Rooms.Contracts;

namespace Hv.Rooms.Infrastructure;
public sealed class CriticalIncidentQuery(IOperationalStore store) : ICriticalIncidentQuery
{
    public async Task LockAsync(Guid incidentId,Guid roomId,CancellationToken ct)=>
        _=await store.GetIncidentAsync(incidentId,true,ct);
    public async Task<bool?> AffectsAsync(Guid incidentId,Guid roomId,DateOnly arrival,DateOnly departure,DateTimeOffset now,CancellationToken ct)
    {
        var incident=await store.GetIncidentAsync(incidentId,false,ct);
        if(incident is null || incident.RoomId!=roomId || incident.Severity!="CRITICA" || incident.Status!="ABIERTA" || incident.BlockId is not Guid blockId || incident.CreatedAt>now)return false;
        var block=await store.GetBlockAsync(blockId,false,ct);
        return block is not null && block.RoomId==roomId && block.Kind=="CRITICO" && (block.ClosedAt is null || block.ClosedAt>now) && departure>block.StartDate;
    }
}
