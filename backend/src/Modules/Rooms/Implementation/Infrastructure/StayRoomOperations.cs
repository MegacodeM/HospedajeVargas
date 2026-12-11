using Hv.Rooms.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hv.Rooms.Infrastructure;

public sealed class StayRoomOperations(InventoryDb inventory, CleaningTaskDb tasks) : IStayRoomOperations
{
    public Task<StayRoomState?> GetAsync(Guid roomId, CancellationToken ct) =>
        inventory.Database.SqlQuery<StayRoomState>($"""SELECT active AS "Active",occupancy AS "Occupancy",cleaning AS "Cleaning" FROM rooms.rooms WHERE id={roomId}""").SingleOrDefaultAsync(ct);
    public Task<bool> HasOpenTaskAsync(Guid roomId, CancellationToken ct) =>
        tasks.Database.SqlQuery<bool>($"""SELECT EXISTS(SELECT FROM rooms.cleaning_tasks WHERE room_id={roomId} AND status IN ('PENDIENTE','EN_LIMPIEZA')) AS "Value" """).SingleAsync(ct);
    public async Task OccupyAsync(Guid roomId, CancellationToken ct)
    {
        var n=await inventory.Database.ExecuteSqlInterpolatedAsync($"UPDATE rooms.rooms SET occupancy='OCUPADA',version=version+1 WHERE id={roomId} AND active AND occupancy='LIBRE' AND cleaning='LIMPIA'",ct);
        if(n!=1) throw new InvalidOperationException("La habitación cambió bajo bloqueo.");
    }
    public async Task ReleaseAsync(Guid roomId, CancellationToken ct)
    {
        var n=await inventory.Database.ExecuteSqlInterpolatedAsync($"UPDATE rooms.rooms SET occupancy='LIBRE',cleaning='PENDIENTE',version=version+1 WHERE id={roomId} AND occupancy='OCUPADA'",ct);
        if(n!=1) throw new InvalidOperationException("La habitación cambió bajo bloqueo.");
    }
    public async Task CreateCleaningTaskAsync(Guid taskId, Guid stayId, Guid roomId, DateTimeOffset now, CancellationToken ct) =>
        _ = await tasks.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO rooms.cleaning_tasks(id,stay_id,room_id,status,created_at,version) VALUES({taskId},{stayId},{roomId},'PENDIENTE',{now},1)",ct);
}
