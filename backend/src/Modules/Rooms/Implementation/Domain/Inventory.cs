using Hv.Rooms.Contracts;
namespace Hv.Rooms.Domain;

public static class InventoryRules
{
    public static string Text(string? input, int limit)
    {
        var text = input?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > limit || text.Contains('\0')) throw new InventoryException(400);
        return text;
    }
    public static string Key(string text, int limit) => Text(text.Normalize().ToUpperInvariant(), limit);
    public static int Capacity(int value) => value is >= 1 and <= 100 ? value : throw new InventoryException(400);
    public static void CheckVersion(long expected, long actual)
    {
        if (expected < 1) throw new InventoryException(400);
        if (expected != actual) throw new InventoryException(409);
    }
}

public sealed class RoomType
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = "";
    public string NormalizedName { get; private set; } = "";
    public string Description { get; private set; } = "";
    public int Capacity { get; private set; }
    public bool Active { get; private set; } = true;
    public long Version { get; private set; }
    public void Set(string name, string description, int capacity, bool active)
    {
        Name = InventoryRules.Text(name,120);
        NormalizedName = InventoryRules.Key(Name,120);
        if (description is null || description.Length > 2000 || description.Contains('\0')) throw new InventoryException(400);
        Description = description.Trim();
        Capacity = InventoryRules.Capacity(capacity);
        Active = active;
        Version++;
    }
    public RoomTypeView View() => new(Id, Name, Description, Capacity, Active, Version);
}
public sealed class Room
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Number { get; private set; } = "";
    public string NormalizedNumber { get; private set; } = "";
    public Guid TypeId { get; private set; }
    public int Capacity { get; private set; }
    public bool Active { get; private set; } = true;
    public bool Published { get; private set; }
    public Guid? PhotoId { get; private set; }
    public string Occupancy { get; private set; } = "LIBRE";
    public string Cleaning { get; private set; } = "LIMPIA";
    public long Version { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public static Room Inspected(CreateRoom input, RoomType type)
    {
        if (!input.InspectionConfirmed || input.InitialCleaning != "LIMPIA") throw new InventoryException(400);
        var room = new Room();
        room.Set(input.Number, type, input.Capacity, true);
        return room;
    }
    public void Set(string number, RoomType type, int capacity, bool active)
    {
        if (!type.Active && (active || type.Id != TypeId)) throw new InventoryException(409);
        Capacity = InventoryRules.Capacity(capacity);
        if (Capacity > type.Capacity) throw new InventoryException(409);
        Number = InventoryRules.Text(number,20);
        NormalizedNumber = InventoryRules.Key(Number,20);
        TypeId = type.Id;
        Active = active;
        Version++;
    }
    public RoomView View() => new(Id, Number, TypeId, Capacity, Active, Published, Occupancy, Cleaning, "OPERATIVA", PhotoId is Guid id ? new RoomPhoto(id,$"/media/rooms/{id:D}.png") : null, Version);
}
