using Hv.Rooms.Contracts;
using Hv.Rooms.Domain;
namespace Hv.Rooms.Application;

public interface IInventoryStore
{
    bool HasTransaction { get; }
    Task<RoomType?> LockTypeAsync(Guid id, CancellationToken ct);
    Task<Room?> LockRoomAsync(Guid id, CancellationToken ct);
    Task<Guid?> FindTypeAsync(Guid room, CancellationToken ct);
    Task<List<Room>> AssociatedAsync(Guid type, CancellationToken ct);
    void Add(RoomType type);
    void Add(Room room);
    Task SaveAsync(CancellationToken ct);
    Task AppendAsync(Room room, CancellationToken ct);
    Task<InventoryPage<RoomTypeView>> TypesAsync(InventoryFilter filter, CancellationToken ct);
    Task<InventoryPage<RoomView>> RoomsAsync(InventoryFilter filter, CancellationToken ct);
    Task<RoomView> ViewAsync(Room room,CancellationToken ct);
}

public sealed class RoomsFacade(IInventoryStore store, IInventoryTransaction transaction, IInventoryCommitments commitments) : IRoomsFacade
{
    public async Task LockTypesAsync(IReadOnlyCollection<Guid> typeIds,CancellationToken ct)
    {
        if(!store.HasTransaction) throw new InvalidOperationException("Se requiere una transacción compartida.");
        foreach(var id in typeIds.Distinct().Order()) await RequiredType(id,ct);
    }
    public async Task LockRoomForTypeAsync(Guid roomId,Guid expectedTypeId,CancellationToken ct)
    {
        if(!store.HasTransaction)throw new InvalidOperationException("Se requiere una transacción compartida.");
        if(roomId==Guid.Empty || expectedTypeId==Guid.Empty)throw new InventoryException(400);
        var room=await store.LockRoomAsync(roomId,ct) ?? throw new InventoryException(404);
        if(room.TypeId!=expectedTypeId)throw new InventoryException(409);
    }
    public async Task LockInventoryAsync(IReadOnlyCollection<Guid> roomIds, CancellationToken ct)
    {
        if (!store.HasTransaction) throw new InvalidOperationException("Se requiere una transacción compartida.");
        var types = new SortedDictionary<Guid,Guid>();
        foreach (var id in roomIds.Distinct())
        {
            if (id == Guid.Empty) throw new InventoryException(400);
            types.Add(id,await store.FindTypeAsync(id,ct) ?? throw new InventoryException(404));
        }
        foreach (var typeId in types.Values.Distinct().Order()) await RequiredType(typeId,ct);
        foreach (var (roomId, typeId) in types)
        {
            var room = await store.LockRoomAsync(roomId,ct);
            if (room?.TypeId != typeId) throw new InventoryException(409);
        }
    }
    public Task<InventoryPage<RoomTypeView>> TypesAsync(InventoryFilter filter, CancellationToken ct) => store.TypesAsync(filter,ct);
    public Task<InventoryPage<RoomView>> RoomsAsync(InventoryFilter filter, CancellationToken ct) => store.RoomsAsync(filter,ct);

    public Task<RoomTypeView> CreateAsync(InventoryActor actor, CreateRoomType input, CancellationToken ct) =>
        transaction.ExecuteAsync(actor, async token =>
        {
            var type = new RoomType();
            type.Set(input.Name,input.Description,input.Capacity,true);
            store.Add(type);
            await store.SaveAsync(token);
            await transaction.AuditAsync(actor,type.Id,token);
            return type.View();
        },ct);

    public Task<RoomTypeView> UpdateAsync(InventoryActor actor, Guid id, UpdateRoomType input, CancellationToken ct) =>
        transaction.ExecuteAsync(actor, async token =>
        {
            var type = await store.LockTypeAsync(id,token) ?? throw new InventoryException(404);
            InventoryRules.CheckVersion(input.Version,type.Version);
            if(input.Description is not null && string.IsNullOrWhiteSpace(input.Description) && (await store.AssociatedAsync(id,token)).Any(r=>r.Published)) throw new InventoryException(409);
            var capacity = InventoryRules.Capacity(input.Capacity ?? type.Capacity);
            var active = input.Active ?? type.Active;
            if (capacity < type.Capacity || (type.Active && !active))
            {
                foreach (var room in await store.AssociatedAsync(id,token))
                {
                    if (room.Capacity > capacity || (room.Active && !active)) throw new InventoryException(409);
                    await CheckCommitments(room.Id,id,capacity,active,token);
                }
            }
            type.Set(input.Name ?? type.Name,input.Description ?? type.Description,capacity,active);
            await store.SaveAsync(token);
            await transaction.AuditAsync(actor,id,token);
            return type.View();
        },ct);

    public Task<RoomView> CreateAsync(InventoryActor actor, CreateRoom input, CancellationToken ct) =>
        transaction.ExecuteAsync(actor, async token =>
        {
            var type = await RequiredType(input.TypeId,token);
            var room = Room.Inspected(input,type);
            store.Add(room);
            return await SaveRoom(actor,room,token);
        },ct);

    public Task<RoomView> UpdateAsync(InventoryActor actor, Guid id, UpdateRoom input, CancellationToken ct) =>
        transaction.ExecuteAsync(actor, async token =>
        {
            var oldType = await store.FindTypeAsync(id,token) ?? throw new InventoryException(404);
            var nextType = input.TypeId ?? oldType;
            var types = new Dictionary<Guid,RoomType>();
            foreach (var key in new[] { oldType,nextType }.Distinct().Order())
                types.Add(key,await RequiredType(key,token));
            var room = await store.LockRoomAsync(id,token) ?? throw new InventoryException(404);
            InventoryRules.CheckVersion(input.Version,room.Version);
            if (room.TypeId != oldType) throw new InventoryException(409);
            var active = input.Active ?? room.Active;
            if(room.Published && !active) throw new InventoryException(409);
            var capacity = InventoryRules.Capacity(input.Capacity ?? room.Capacity);
            if ((room.Active && !active) || capacity < room.Capacity || nextType != oldType)
            {
                if (room.Occupancy != "LIBRE" || room.Cleaning != "LIMPIA") throw new InventoryException(409);
                await CheckCommitments(id,nextType,capacity,active,token);
            }
            room.Set(input.Number ?? room.Number,types[nextType],capacity,active);
            return await SaveRoom(actor,room,token);
        },ct);
    private async Task<RoomType> RequiredType(Guid id,CancellationToken ct)
    {
        if (id == Guid.Empty) throw new InventoryException(400);
        return await store.LockTypeAsync(id,ct) ?? throw new InventoryException(409);
    }
    private async Task CheckCommitments(Guid room,Guid type,int capacity,bool active,CancellationToken ct)
    {
        var allowed = await commitments.AllowsChangeAsync(room,type,capacity,active,ct);
        if (allowed != true) throw new InventoryException(allowed is null ? 503 : 409);
    }
    private async Task<RoomView> SaveRoom(InventoryActor actor,Room room,CancellationToken ct)
    {
        await store.SaveAsync(ct);
        await store.AppendAsync(room,ct);
        await transaction.AuditAsync(actor,room.Id,ct);
        return await store.ViewAsync(room,ct);
    }
}
