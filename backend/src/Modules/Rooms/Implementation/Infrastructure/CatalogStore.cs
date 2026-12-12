using Hv.Rooms.Application;
using Hv.Rooms.Contracts;
using Microsoft.EntityFrameworkCore;
namespace Hv.Rooms.Infrastructure;
public sealed class CatalogStore(InventoryDb db,IOperationalStore? operational=null) : ICatalogStore
{
    public async Task<RoomView?> RoomAsync(Guid id,CancellationToken ct)
    {
        var room=await db.Rooms.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct);
        return room is null?null:await new InventoryStore(db,operational).ViewAsync(room,ct);
    }
    public Task<bool> EligibleAsync(Guid id,CancellationToken ct)=>db.Database.SqlQuery<bool>($"""
        SELECT EXISTS(SELECT FROM rooms.rooms r JOIN rooms.room_types t ON t.id=r.type_id JOIN rooms.photos p ON p.id=r.photo_id AND p.room_id=r.id
        WHERE r.id={id} AND r.active AND t.active AND r.capacity>0 AND r.capacity<=t.capacity AND length(trim(r.number))>0
        AND length(trim(t.name))>0 AND length(trim(t.description))>0) AS "Value"
        """).SingleAsync(ct);
    public async Task SetPhotoAsync(Guid room,long version,PreparedRoomPhoto photo,CancellationToken ct)
    {
        var key=$"rooms/{photo.Id:D}.png";
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO rooms.photos(id,room_id,storage_key,content_type,width,height,byte_size,sha256) VALUES({photo.Id},{room},{key},'image/png',{photo.Width},{photo.Height},{(long)photo.Bytes.Length},{photo.Sha256})",ct);
        if(await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE rooms.rooms SET photo_id={photo.Id},version=version+1 WHERE id={room} AND version={version}",ct)!=1) throw new InventoryException(409);
    }
    public async Task SetPublicationAsync(Guid room,long version,bool publish,CancellationToken ct)
    {
        if(await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE rooms.rooms SET published={publish},version=version+1 WHERE id={room} AND version={version}",ct)!=1) throw new InventoryException(409);
    }
    private IQueryable<CatalogRow> Query()=>db.Database.SqlQuery<CatalogRow>($"""
        SELECT r.id AS "Id",r.type_id AS "TypeId",t.name AS "TypeName",r.capacity AS "Capacity",t.description AS "Description",r.photo_id AS "PhotoId"
        FROM rooms.rooms r JOIN rooms.room_types t ON t.id=r.type_id JOIN rooms.photos p ON p.id=r.photo_id AND p.room_id=r.id
        WHERE r.active AND r.published AND t.active
        """);
    public async Task<InventoryPage<CatalogRow>> ListAsync(CatalogFilter f,CancellationToken ct)
    {
        var q=Query().Where(x=>(f.TypeId==null || x.TypeId==f.TypeId) && (f.Guests==null || x.Capacity>=f.Guests));
        var count=await q.CountAsync(ct);var skip=((long)f.Page-1)*f.PageSize;
        var rows=skip>=count ? [] : await q.OrderBy(x=>x.TypeName).ThenBy(x=>x.Id).Skip((int)skip).Take(f.PageSize).ToListAsync(ct);
        return new(rows,f.Page,f.PageSize,count);
    }
    public Task<CatalogRow?> DetailAsync(Guid id,CancellationToken ct)=>Query().SingleOrDefaultAsync(x=>x.Id==id,ct);
    public Task<bool> IsPublicPhotoAsync(Guid id,CancellationToken ct)=>db.Database.SqlQuery<bool>($"""
        SELECT EXISTS(SELECT FROM rooms.rooms WHERE photo_id={id} AND active AND published) AS "Value"
        """).SingleAsync(ct);
}
