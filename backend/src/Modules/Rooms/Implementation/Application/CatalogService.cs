using System.Globalization;
using Hv.Rooms.Contracts;
using Hv.Rooms.Domain;
namespace Hv.Rooms.Application;
public sealed record PreparedRoomPhoto(Guid Id,byte[] Bytes,byte[] Sha256,int Width,int Height);
public sealed record CatalogRow(Guid Id,Guid TypeId,string TypeName,int Capacity,string Description,Guid PhotoId);
public interface IRoomMediaStore
{
    Task<PreparedRoomPhoto> PrepareAsync(Stream file,CancellationToken ct);
    Task PublishAsync(PreparedRoomPhoto photo,CancellationToken ct);
    RoomMedia Open(Guid id);
}
public interface ICatalogStore
{
    Task<RoomView?> RoomAsync(Guid id,CancellationToken ct);
    Task<bool> EligibleAsync(Guid id,CancellationToken ct);
    Task SetPhotoAsync(Guid room,long version,PreparedRoomPhoto photo,CancellationToken ct);
    Task SetPublicationAsync(Guid room,long version,bool publish,CancellationToken ct);
    Task<InventoryPage<CatalogRow>> ListAsync(CatalogFilter f,CancellationToken ct);
    Task<CatalogRow?> DetailAsync(Guid id,CancellationToken ct);
    Task<bool> IsPublicPhotoAsync(Guid id,CancellationToken ct);
}
public interface ICatalogTransaction
{
    Task<T> WriteAsync<T>(InventoryActor actor,Func<CancellationToken,Task<T>> work,CancellationToken ct);
    Task<T> ReadAsync<T>(Func<CancellationToken,Task<T>> work,CancellationToken ct);
    Task LockRoomAsync(Guid id,CancellationToken ct);
    Task<decimal?> ReferencePriceAsync(Guid type,CancellationToken ct);
    Task ChangedAsync(InventoryActor actor,Guid room,CancellationToken ct);
}
public sealed class CatalogService(ICatalogStore store,IRoomMediaStore media,ICatalogTransaction tx) : IRoomCatalogFacade
{
    public async Task<RoomView> PhotoAsync(InventoryActor actor,Guid id,long version,Stream file,CancellationToken ct)
    {
        if(id==Guid.Empty || version<1) throw new InventoryException(400);
        var photo=await media.PrepareAsync(file,ct);
        return await tx.WriteAsync(actor,async t=>
        {
            await tx.LockRoomAsync(id,t); var room=await store.RoomAsync(id,t) ?? throw new InventoryException(404);
            InventoryRules.CheckVersion(version,room.Version);
            await store.SetPhotoAsync(id,version,photo,t); await tx.ChangedAsync(actor,id,t); await media.PublishAsync(photo,t);
            return (await store.RoomAsync(id,t))!;
        },ct);
    }
    public Task<RoomView> PublishAsync(InventoryActor actor,Guid id,PublicationEdit edit,CancellationToken ct)
    {
        if(id==Guid.Empty || edit.Version<1) throw new InventoryException(400);
        return tx.WriteAsync(actor,async t=>
        {
            await tx.LockRoomAsync(id,t); var room=await store.RoomAsync(id,t) ?? throw new InventoryException(404);
            InventoryRules.CheckVersion(edit.Version,room.Version);
            if(edit.Published)
            {
                if(!await store.EligibleAsync(id,t) || await tx.ReferencePriceAsync(room.TypeId,t) is null || room.Photo is not RoomPhoto photo) throw new InventoryException(409);
                using var file=media.Open(photo.Id).Bytes;
            }
            await store.SetPublicationAsync(id,edit.Version,edit.Published,t); await tx.ChangedAsync(actor,id,t);
            return (await store.RoomAsync(id,t))!;
        },ct);
    }
    public Task<InventoryPage<PublicRoom>> ListAsync(CatalogFilter f,CancellationToken ct)
    {
        if(f.Page<1 || f.PageSize is <1 or >50 || f.TypeId==Guid.Empty || f.Guests is <1 or >100) throw new InventoryException(400);
        return tx.ReadAsync(async t=>
        {
            var rows=await store.ListAsync(f,t); var items=new List<PublicRoom>();
            foreach(var row in rows.Items) items.Add(await Public(row,t));
            return new InventoryPage<PublicRoom>(items,rows.Page,rows.PageSize,rows.Total);
        },ct);
    }
    public Task<PublicRoom> DetailAsync(Guid id,CancellationToken ct)
    {
        if(id==Guid.Empty) throw new InventoryException(400);
        return tx.ReadAsync(async t=>await Public(await store.DetailAsync(id,t) ?? throw new InventoryException(404),t),ct);
    }
    private async Task<PublicRoom> Public(CatalogRow row,CancellationToken ct)
    {
        var price=await tx.ReferencePriceAsync(row.TypeId,ct) ?? throw new InventoryException(503);
        return new(row.Id,row.TypeName,row.Capacity,row.Description,new(row.PhotoId,$"/media/rooms/{row.PhotoId:D}.png"),price.ToString("F2",CultureInfo.InvariantCulture),"PEN");
    }
    public async Task<RoomMedia?> OpenPhotoAsync(Guid id,CancellationToken ct) => await store.IsPublicPhotoAsync(id,ct) ? media.Open(id) : null;
}
