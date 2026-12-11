using Hv.Reservations.Domain;
using Xunit;
namespace Hv.UnitTests;

public sealed class CancellationRulesTests
{
    [Fact] public void Cancellation_cutoff_is_exclusive_and_uses_frozen_policy_time_in_Lima()
    {
        var arrival=new DateOnly(2027,1,10);var cutoff=new DateTimeOffset(2027,1,10,19,0,0,TimeSpan.Zero);
        Assert.True(CancellationRules.BeforeCheckIn(cutoff.AddTicks(-1),arrival,new TimeOnly(14,0)));
        Assert.False(CancellationRules.BeforeCheckIn(cutoff,arrival,new TimeOnly(14,0)));
        Assert.True(CancellationRules.BeforeCheckIn(cutoff,arrival,new TimeOnly(15,0)));
    }
    [Fact] public void NoShow_starts_at_next_Lima_midnight()
    {
        var midnight=new DateTimeOffset(2027,1,11,5,0,0,TimeSpan.Zero);var arrival=new DateOnly(2027,1,10);
        Assert.False(CancellationRules.NoShowAllowed(midnight.AddTicks(-1),arrival));
        Assert.True(CancellationRules.NoShowAllowed(midnight,arrival));
    }
}
