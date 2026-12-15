using Hv.Reservations.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

[assembly: HostingStartup(typeof(Hv.T22.TestClock.Startup))]
namespace Hv.T22.TestClock;
public sealed class Startup : IHostingStartup
{
    public void Configure(IWebHostBuilder builder) => builder.ConfigureServices(services =>
        services.AddSingleton<IStartupFilter, ClockFilter>());
}
public sealed class ClockFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(async (context, following) =>
        {
            if (context.Request.Path.Value is { } path && (path.EndsWith("/check-in", StringComparison.Ordinal) || path.EndsWith("/check-out", StringComparison.Ordinal)))
            {
                var service = context.RequestServices.GetRequiredService<IStayService>();
                var field = service.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .Single(f => typeof(IStayClock).IsAssignableFrom(f.FieldType));
                field.SetValue(service, new LocalStayClock());
                context.Response.Headers["X-T22-Test-Clock"] = "min-14:30-Lima";
            }
            await following();
        });
        next(app);
    };
}
public sealed class LocalStayClock : IStayClock
{
    public Task<DateTimeOffset> EffectiveNowAsync(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var localDate = TimeZoneInfo.ConvertTime(now, TimeZoneInfo.FindSystemTimeZoneById("America/Lima")).Date;
        var minimum = new DateTimeOffset(localDate.AddHours(14).AddMinutes(30), TimeSpan.FromHours(-5)).ToUniversalTime();
        return Task.FromResult(now > minimum ? now : minimum);
    }
}
