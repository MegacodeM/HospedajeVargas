using System.Security.Cryptography;
using System.Text.Json;
using Hv.Billing.Application;
using Hv.Billing.Contracts;
using Microsoft.AspNetCore.DataProtection;
namespace Hv.Billing.Infrastructure;
public sealed class QuoteToken(IDataProtectionProvider provider) : IQuoteToken
{
    private readonly IDataProtector protector=provider.CreateProtector("HospedajeVargas.Billing.Quote.v1");
    public string Protect(QuoteSnapshot snapshot)=>protector.Protect(JsonSerializer.Serialize(snapshot));
    public QuoteSnapshot Unprotect(string token)
    {
        if(string.IsNullOrWhiteSpace(token) || token.Length>32000) throw new PricingFault(400);
        try { return JsonSerializer.Deserialize<QuoteSnapshot>(protector.Unprotect(token)) ?? throw new PricingFault(400); }
        catch(Exception e) when(e is CryptographicException or JsonException or FormatException or ArgumentException) { throw new PricingFault(400); }
    }
}
