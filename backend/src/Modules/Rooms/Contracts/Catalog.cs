namespace Hv.Rooms.Contracts;
public sealed record RoomPhoto(Guid Id,string Url);
public sealed record PublicationEdit([property: System.Text.Json.Serialization.JsonRequired] bool Published,[property: System.Text.Json.Serialization.JsonRequired] long Version);
public sealed record PublicRoom(Guid Id,string TypeName,int Capacity,string Description,RoomPhoto Photo,string IndicativeNightPrice,string Currency);
public sealed record CatalogFilter(int Page,int PageSize,Guid? TypeId,int? Guests);
public sealed record RoomMedia(Stream Bytes,string ContentType);
public interface IRoomCatalogFacade
{
    Task<RoomView> PhotoAsync(InventoryActor actor,Guid room,long version,Stream file,CancellationToken ct);
    Task<RoomView> PublishAsync(InventoryActor actor,Guid room,PublicationEdit edit,CancellationToken ct);
    Task<InventoryPage<PublicRoom>> ListAsync(CatalogFilter filter,CancellationToken ct);
    Task<PublicRoom> DetailAsync(Guid room,CancellationToken ct);
    Task<RoomMedia?> OpenPhotoAsync(Guid photo,CancellationToken ct);
}

public interface IPublicCatalogReader
{
    Task<InventoryPage<PublicRoom>> ListAsync(CatalogFilter filter, CancellationToken ct);
    Task<PublicRoom> DetailAsync(Guid room, CancellationToken ct);
}
