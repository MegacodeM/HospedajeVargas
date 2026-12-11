using Hv.Website.Contracts;
using Hv.Website.Domain;
using Xunit;
namespace Hv.UnitTests;

public sealed class WebsiteRulesTests
{
    [Fact]
    public void Policy_complement_rejects_operational_claims()
    {
        Assert.Equal("Gracias por elegir nuestro hospedaje.", ContentRules.PolicyComplement("Gracias por elegir nuestro hospedaje."));
        Assert.Equal(400, Assert.Throws<ContentFault>(() => ContentRules.PolicyComplement("Puede cancelar en cualquier momento.")).Status);
    }
    [Theory]
    [InlineData("javascript:example")]
    [InlineData("<b>Título</b>")]
    [InlineData("dato\0oculto")]
    public void Public_copy_is_plain_text(string value) =>
        Assert.Equal(400, Assert.Throws<ContentFault>(() => ContentRules.Text(value, 160)).Status);

    [Theory]
    [InlineData(null, null)]
    [InlineData("incorrecto", null)]
    [InlineData(null, "sin número")]
    public void Contact_requires_a_valid_channel(string? email, string? phone) =>
        Assert.Equal(400, Assert.Throws<ContentFault>(() => ContentRules.Contact(new(phone, email, "Caso académico", 1))).Status);
}
