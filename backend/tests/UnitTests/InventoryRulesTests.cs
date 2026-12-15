using Hv.Rooms.Contracts;
using Hv.Rooms.Domain;
using Xunit;

namespace Hv.UnitTests;

public sealed class InventoryRulesTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void RoomType_rejects_capacity_outside_inventory_limits(int capacity)
    {
        var type = new RoomType();
        Assert.Equal(400,Assert.Throws<InventoryException>(() => type.Set("Doble","",capacity,true)).Status);
    }

    [Theory]
    [InlineData(false,"LIMPIA")]
    [InlineData(true,"PENDIENTE")]
    [InlineData(true,"EN_LIMPIEZA")]
    public void Initial_cleaning_requires_inspection_and_clean_result(bool inspected,string cleaning)
    {
        var type = new RoomType();
        type.Set("Doble","",2,true);
        var input = new CreateRoom("A01",type.Id,2,cleaning,inspected);
        Assert.Equal(400,Assert.Throws<InventoryException>(()=>Room.Inspected(input,type)).Status);
    }

    [Fact]
    public void Renumbering_preserves_independent_states_and_publication()
    {
        var type = new RoomType();
        type.Set(" Doble ","",2,true);
        var room = Room.Inspected(new CreateRoom(" a01 ",type.Id,1,"LIMPIA",true),type);
        var before = room.View();
        room.Set(" a02 ",type,2,true);
        Assert.Equal("A02",room.NormalizedNumber);
        Assert.Equal(before with { Number="a02",Capacity=2,Version=2 },room.View());
    }

    [Fact]
    public void Room_cannot_be_activated_with_inactive_type_or_exceed_its_capacity()
    {
        var type = new RoomType();
        type.Set("Doble", "", 2, true);
        var room = Room.Inspected(new CreateRoom("A01", type.Id, 2, "LIMPIA", true), type);
        Assert.Equal(409, Assert.Throws<InventoryException>(() => room.Set("A01", type, 3, true)).Status);
        type.Set("Doble", "", 2, false);
        Assert.Equal(409, Assert.Throws<InventoryException>(() => room.Set("A01", type, 2, true)).Status);
    }
}
