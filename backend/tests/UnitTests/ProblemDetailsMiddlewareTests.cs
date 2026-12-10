using System.Text.Json;
using HospedajeVargas.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Hv.UnitTests;

public class ProblemDetailsMiddlewareTests
{
    [Theory]
    [InlineData(400, "VALIDATION_ERROR")]
    [InlineData(401, "AUTHENTICATION_REQUIRED")]
    [InlineData(403, "FORBIDDEN")]
    [InlineData(409, "VERSION_CONFLICT")]
    [InlineData(500, "INTERNAL_ERROR")]
    public async Task Statuses_are_problem_details_with_correlation(int status, string code)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var correlation = Guid.NewGuid();
        context.Request.Headers["X-Correlation-ID"] = correlation.ToString();
        var middleware = new ProblemDetailsMiddleware(c => { c.Response.StatusCode = status; return Task.CompletedTask; }, NullLogger<ProblemDetailsMiddleware>.Instance);
        await middleware.InvokeAsync(context);
        context.Response.Body.Position = 0;
        using var json = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal(status, json.RootElement.GetProperty("status").GetInt32());
        Assert.Equal(code, json.RootElement.GetProperty("code").GetString());
        Assert.Equal(correlation.ToString(), context.Response.Headers["X-Correlation-ID"].ToString());
        Assert.Equal("application/problem+json", context.Response.ContentType);
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task Unexpected_exception_does_not_expose_sensitive_details()
    {
        const string sensitive = "SensitiveExamplePasswordToken";
        var context = new DefaultHttpContext(); context.Response.Body = new MemoryStream();
        var middleware = new ProblemDetailsMiddleware(_ => throw new InvalidOperationException(sensitive), NullLogger<ProblemDetailsMiddleware>.Instance);
        await middleware.InvokeAsync(context);
        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body);
        Assert.DoesNotContain(sensitive, await reader.ReadToEndAsync());
        Assert.Equal(500, context.Response.StatusCode);
    }

    [Fact]
    public async Task Validation_exception_returns_safe_errors_map()
    {
        var context = new DefaultHttpContext(); context.Response.Body = new MemoryStream();
        var middleware = new ProblemDetailsMiddleware(_ => throw new RequestValidationException(), NullLogger<ProblemDetailsMiddleware>.Instance);
        await middleware.InvokeAsync(context);
        context.Response.Body.Position = 0;
        using var json = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal(400, context.Response.StatusCode);
        Assert.True(json.RootElement.GetProperty("errors").TryGetProperty("request", out _));
    }

    [Fact]
    public async Task Concurrency_exception_maps_to_409()
    {
        var context = new DefaultHttpContext(); context.Response.Body = new MemoryStream();
        var middleware = new ProblemDetailsMiddleware(_ => throw new DbUpdateConcurrencyException(), NullLogger<ProblemDetailsMiddleware>.Instance);
        await middleware.InvokeAsync(context);
        Assert.Equal(409, context.Response.StatusCode);
    }
}
