using Hv.Billing.Application;
using Hv.Billing.Contracts;
using Xunit;

namespace Hv.UnitTests;

public sealed class PricingValidationTests
{
    private static readonly PricingActor Actor = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Theory]
    [InlineData("0.00")]
    [InlineData("-1.00")]
    [InlineData("1")]
    [InlineData("1.0")]
    [InlineData("1.001")]
    [InlineData("1,00")]
    [InlineData("1000000.00")]
    [InlineData("NaN")]
    [InlineData("")]
    public void Base_rate_rejects_invalid_pen_amounts_before_persistence(string amount)
    {
        var service = new PricingService(null!, null!);
        Assert.Equal(400, Assert.Throws<PricingFault>(() => { _ = service.SetBaseAsync(Actor, Guid.NewGuid(), new BaseEdit(amount, 0), default); }).Status);
    }

    [Fact]
    public void Festive_rate_rejects_empty_or_reversed_period_before_persistence()
    {
        var service = new PricingService(null!, null!);
        var day = new DateOnly(2027, 1, 1);
        foreach (var end in new[] { day, day.AddDays(-1) })
            Assert.Equal(400, Assert.Throws<PricingFault>(() => { _ = service.CreateFestiveAsync(Actor, new FestiveCreate(Guid.NewGuid(), day, end, "10.00"), default); }).Status);
    }
}
