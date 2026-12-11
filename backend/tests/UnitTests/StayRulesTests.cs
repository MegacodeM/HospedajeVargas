using Hv.Reservations.Domain;
using Xunit;

namespace Hv.UnitTests;

public sealed class StayRulesTests
{
    [Theory]
    [InlineData("2026-12-11T18:59:59Z", false)]
    [InlineData("2026-12-11T19:00:00Z", true)]
    [InlineData("2026-12-12T04:59:59Z", true)]
    [InlineData("2026-12-12T05:00:00Z", false)]
    [InlineData("2026-12-10T19:00:00Z", false)]
    public void Check_in_is_limited_to_arrival_day_after_the_local_cutoff(string instant, bool expected)
    {
        Assert.Equal(expected, StayRules.CheckInAllowed(DateTimeOffset.Parse(instant), new DateOnly(2026, 12, 11), new TimeOnly(14, 0)));
    }
}
