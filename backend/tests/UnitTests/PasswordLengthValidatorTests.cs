using Hv.Identity.Application;
using Hv.Identity.Domain;
using Xunit;

namespace Hv.UnitTests;

public class PasswordLengthValidatorTests
{
    [Theory]
    [InlineData(11, false)]
    [InlineData(12, true)]
    [InlineData(128, true)]
    [InlineData(129, false)]
    public async Task Enforces_documented_boundaries_without_trimming(int length, bool expected)
    {
        var validator = new PasswordLengthValidator();
        var result = await validator.ValidateAsync(null!, new HvUser(), new string(' ', length));
        Assert.Equal(expected, result.Succeeded);
    }
}
