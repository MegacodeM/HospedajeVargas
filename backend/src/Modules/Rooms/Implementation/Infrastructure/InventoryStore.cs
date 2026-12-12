using Hv.Rooms.Domain;
using Hv.Rooms.Contracts;
using Hv.Rooms.Application;
using Microsoft.EntityFrameworkCore;
using Npgsql;
namespace Hv.Rooms.Infrastructure;

public sealed class InventoryDb(DbContextOptions<InventoryDb> options) : DbContext(options)
{
    public DbSet<RoomType> Types => Set<RoomType>();
    public DbSet<Room> Rooms => Set<Room>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<RoomType>().ToTable("room_types","rooms");
        b.Entity<Room>().ToTable("rooms","rooms");
        b.Entity<Room>().Property(r=>r.CreatedAt).HasDefaultValueSql("clock_timestamp()");
        foreach (var entity in b.Model.GetEntityTypes())
            foreach (var property in entity.GetProperties())
                property.SetColumnName(System.Text.Json.JsonNamingPolicy.SnakeCaseLower.ConvertName(property.Name));
    }
}
public sealed class UnknownCommitments : IInventoryCommitments
{
    public Task<bool?> AllowsChangeAsync(Guid roomId,Guid typeId,int capacity,bool active,CancellationToken ct) => Task.FromResult<bool?>(null);
}
public sealed class InventoryStore(InventoryDb db,IOperationalStore? operational=null) : IInventoryStore
{
    public bool HasTransaction => db.Database.CurrentTransaction != null;
    public Task<RoomType?> LockTypeAsync(Guid id,CancellationToken ct) => db.Types.FromSqlInterpolated($"SELECT * FROM rooms.room_types WHERE id={id} FOR UPDATE").SingleOrDefaultAsync(ct);
    public Task<Room?> LockRoomAsync(Guid id,CancellationToken ct) => db.Rooms.FromSqlInterpolated($"SELECT * FROM rooms.rooms WHERE id={id} FOR UPDATE").SingleOrDefaultAsync(ct);
    public Task<Guid?> FindTypeAsync(Guid id,CancellationToken ct) => db.Rooms.Where(r=>r.Id==id).Select(r=>(Guid?)r.TypeId).SingleOrDefaultAsync(ct);
    public Task<List<Room>> AssociatedAsync(Guid id,CancellationToken ct) => db.Rooms.FromSqlInterpolated($"SELECT * FROM rooms.rooms WHERE type_id={id} ORDER BY id FOR UPDATE").ToListAsync(ct);
    public void Add(RoomType type) => db.Types.Add(type);
    public void Add(Room room) => db.Rooms.Add(room);
    public async Task SaveAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" }) { throw new InventoryException(409); }
    }
    public async Task AppendAsync(Room room,CancellationToken ct)
    {
        var view=await ViewAsync(room,ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO rooms.inventory_history(id,room_id,sequence,active,type_id,capacity,operability_snapshot) VALUES ({Guid.NewGuid()},{room.Id},{room.Version},{room.Active},{room.TypeId},{room.Capacity},{view.Operability})",ct);
    }
    public async Task<RoomView> ViewAsync(Room room,CancellationToken ct)
    {
        if(operational is null)return room.View();
        var now=await db.Database.SqlQuery<DateTimeOffset>($"""SELECT clock_timestamp() AS "Value" """).SingleAsync(ct);
        return room.View() with {Operability=await operational.StateAsync(room.Id,now,ct)};
    }
    public async Task<InventoryPage<RoomTypeView>> TypesAsync(InventoryFilter f,CancellationToken ct)
    {
        var query = db.Types.AsNoTracking().Where(t=>f.Active==null || t.Active==f.Active);
        var total = await query.CountAsync(ct);
        var skip = ((long)f.Page-1)*f.PageSize;
        var rows = skip >= total ? [] : await query.OrderBy(t=>t.NormalizedName).ThenBy(t=>t.Id).Skip((int)skip).Take(f.PageSize).ToListAsync(ct);
        return new(rows.Select(t=>t.View()).ToArray(),f.Page,f.PageSize,total);
    }
    public async Task<InventoryPage<RoomView>> RoomsAsync(InventoryFilter f,CancellationToken ct)
    {
        var query = db.Rooms.AsNoTracking().Where(r=>(f.Active==null || r.Active==f.Active) && (f.TypeId==null || r.TypeId==f.TypeId));
        var total = await query.CountAsync(ct);
        var skip = ((long)f.Page-1)*f.PageSize;
        var rows = skip >= total ? [] : await query.OrderBy(r=>r.NormalizedNumber).ThenBy(r=>r.Id).Skip((int)skip).Take(f.PageSize).ToListAsync(ct);
        var views=new List<RoomView>();foreach(var room in rows)views.Add(await ViewAsync(room,ct));
        return new(views,f.Page,f.PageSize,total);
    }
}
