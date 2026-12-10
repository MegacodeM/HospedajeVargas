using Hv.BuildingBlocks.Time;
using Xunit;

namespace Hv.UnitTests;

public class SystemClockTests
{
    [Fact]
    public void Clock_uses_injected_time_provider()
    {
        var instant = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        var clock = new SystemClock(new FixedTimeProvider(instant));
        Assert.Equal(instant, clock.UtcNow);
    }

    private sealed class FixedTimeProvider(DateTimeOffset instant) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => instant;
    }
}
