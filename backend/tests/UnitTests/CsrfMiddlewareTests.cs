using HospedajeVargas.Api.Security;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Hv.UnitTests;

public sealed class CsrfMiddlewareTests
{
    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task Unsafe_methods_require_a_real_antiforgery_token(string method)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
        services.AddSingleton<IDataProtectionProvider, EphemeralDataProtectionProvider>();
        await using var provider = services.BuildServiceProvider();
        var antiforgery = provider.GetRequiredService<IAntiforgery>();
        var issue = new DefaultHttpContext { RequestServices = provider };
        issue.Request.Scheme = "https";
        var tokens = antiforgery.GetAndStoreTokens(issue);
        var cookie = issue.Response.Headers.SetCookie.ToString().Split(';')[0];

        var nextCalled = false;
        var middleware = new CsrfMiddleware(_ => { nextCalled = true; return Task.CompletedTask; });
        var missing = new DefaultHttpContext { RequestServices = provider };
        missing.Request.Method = method;
        missing.Request.Scheme = "https";
        await middleware.InvokeAsync(missing, antiforgery);
        Assert.Equal(StatusCodes.Status400BadRequest, missing.Response.StatusCode);
        Assert.False(nextCalled);

        var valid = new DefaultHttpContext { RequestServices = provider };
        valid.Request.Method = method;
        valid.Request.Scheme = "https";
        valid.Request.Headers.Cookie = cookie;
        valid.Request.Headers["X-CSRF-TOKEN"] = tokens.RequestToken;
        await middleware.InvokeAsync(valid, antiforgery);
        Assert.True(nextCalled);
    }
}
