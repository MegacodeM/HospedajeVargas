using Hv.BuildingBlocks.Events;
using Xunit;

namespace Hv.UnitTests;

public class OutboxRoutingTests
{
    [Theory]
    [InlineData(OutboxProducer.Reservations, OutboxEventType.ReservationConfirmed, OutboxConsumer.Notifications)]
    [InlineData(OutboxProducer.Reservations, OutboxEventType.StayCheckedOut, OutboxConsumer.Notifications)]
    [InlineData(OutboxProducer.Rooms, OutboxEventType.CleaningAssigned, OutboxConsumer.Notifications)]
    [InlineData(OutboxProducer.Billing, OutboxEventType.PublicProjectionChanged, OutboxConsumer.CacheInvalidation)]
    [InlineData(OutboxProducer.Website, OutboxEventType.PublicProjectionChanged, OutboxConsumer.CacheInvalidation)]
    public void Maps_only_documented_producer_and_event_pairs(OutboxProducer producer, OutboxEventType type, OutboxConsumer expected) =>
        Assert.Equal(expected, OutboxRouting.Resolve(producer, type));

    [Fact]
    public void Rejects_wrong_producer() =>
        Assert.Throws<ArgumentException>(() => OutboxRouting.Resolve(OutboxProducer.Billing, OutboxEventType.CleaningAssigned));
}
