using System.Net;
using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;
using HospedajeVargas.Api.Middleware;
using HospedajeVargas.Api.Orchestration;
using HospedajeVargas.Api.Security;
using Hv.Billing.Application;
using Hv.Billing.Contracts;
using Hv.Billing.Infrastructure;
using Hv.Billing.Presentation;
using Hv.BuildingBlocks.Events;
using Hv.BuildingBlocks.Time;
using Hv.Identity.Application;
using Hv.Identity.Contracts;
using Hv.Identity.Infrastructure;
using Hv.Identity.Presentation;
using Hv.Notifications.Application;
using Hv.Notifications.Contracts;
using Hv.Notifications.Infrastructure;
using Hv.Reporting.Contracts;
using Hv.Reporting.Infrastructure;
using Hv.Reservations.Application;
using Hv.Reservations.Contracts;
using Hv.Reservations.Infrastructure;
using Hv.Reservations.Presentation;
using Hv.Rooms.Application;
using Hv.Rooms.Contracts;
using Hv.Rooms.Infrastructure;
using Hv.Rooms.Presentation;
using Hv.Website.Application;
using Hv.Website.Contracts;
using Hv.Website.Infrastructure;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Text.Encodings.Web;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
namespace Hv.IntegrationTests;

// Test-only host: authentication and operational blocks are explicit fixtures; all integrity uses PostgreSQL.
internal sealed class FixtureBlocks(NpgsqlConnection connection) : IOperationalEligibility
{
    public async Task LockAsync(Guid roomId,DateOnly arrival,DateOnly departure,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("SELECT room_id FROM reservations.test_operational_blocks WHERE room_id=@room ORDER BY ctid FOR UPDATE",connection);
        cmd.Parameters.AddWithValue("room",roomId);await cmd.ExecuteNonQueryAsync(ct);
    }
    public async Task<bool?> AllowsAsync(Guid roomId,DateOnly arrival,DateOnly departure,DateTimeOffset now,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("""
            SELECT NOT EXISTS(SELECT FROM reservations.test_operational_blocks WHERE room_id=@room AND closed_at IS NULL
              AND (kind='CRITICAL' OR (kind='PLANNED' AND period && daterange(@arrival,@departure,'[)'))))
            """,connection);
        cmd.Parameters.AddWithValue("room",roomId);cmd.Parameters.AddWithValue("arrival",arrival);cmd.Parameters.AddWithValue("departure",departure);
        return (bool)(await cmd.ExecuteScalarAsync(ct))!;
    }
}
internal sealed class FixtureIncidents(NpgsqlConnection connection) : ICriticalIncidentQuery
{
    public async Task LockAsync(Guid incidentId,Guid roomId,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("SELECT id FROM reservations.test_critical_incidents WHERE id=@id AND room_id=@room FOR UPDATE",connection);
        cmd.Parameters.AddWithValue("id",incidentId);cmd.Parameters.AddWithValue("room",roomId);await cmd.ExecuteNonQueryAsync(ct);
    }
    public async Task<bool?> AffectsAsync(Guid incidentId,Guid roomId,DateOnly arrival,DateOnly departure,DateTimeOffset now,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("SELECT EXISTS(SELECT FROM reservations.test_critical_incidents WHERE id=@id AND room_id=@room AND is_critical AND active)",connection);
        cmd.Parameters.AddWithValue("id",incidentId);cmd.Parameters.AddWithValue("room",roomId);return (bool)(await cmd.ExecuteScalarAsync(ct))!;
    }
}
internal sealed class FixtureAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options,ILoggerFactory logger,UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options,logger,encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()=>Task.FromResult(AuthenticateResult.NoResult());
}
internal static class ReservationFixtureHost
{
    private sealed class FixedStayClock(DateTimeOffset instant) : IStayClock
    {
        public Task<DateTimeOffset> EffectiveNowAsync(CancellationToken ct)=>Task.FromResult(instant);
    }
    public static async Task<(WebApplication App,Uri Url)> StartAsync(string db,X509Certificate2 cert,DateTimeOffset? stayTime=null,bool operationalUnavailable=false)
    {
        var builder=WebApplication.CreateBuilder(new WebApplicationOptions {EnvironmentName="Development"});
        builder.Logging.ClearProviders();
        builder.Services.ConfigureHttpJsonOptions(o=>o.SerializerOptions.UnmappedMemberHandling=System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow);
        builder.WebHost.ConfigureKestrel(k=>k.Listen(IPAddress.Loopback,0,l=>l.UseHttps(cert)));
        builder.Services.AddAuthorization();builder.Services.AddAntiforgery(o=>{o.HeaderName="X-CSRF-TOKEN";o.Cookie.SecurePolicy=CookieSecurePolicy.Always;});
        builder.Services.AddAuthentication("fixture").AddScheme<AuthenticationSchemeOptions,FixtureAuthenticationHandler>("fixture",_=>{});
        builder.Services.AddSingleton<IClock>(new Hv.BuildingBlocks.Time.SystemClock(TimeProvider.System));builder.Services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
        builder.Services.AddSingleton<OutboxStore>();builder.Services.AddScoped(_=>new NpgsqlConnection(db));
        builder.Services.AddSingleton(_=>NpgsqlDataSource.Create(db));
        builder.Services.AddScoped<INotificationsStore,NotificationsStore>();
        builder.Services.AddScoped<INotificationDelivery>(p=>p.GetRequiredService<INotificationsStore>());
        builder.Services.AddScoped(p=>new IdentityDbContext(new DbContextOptionsBuilder<IdentityDbContext>().UseNpgsql(p.GetRequiredService<NpgsqlConnection>()).Options));
        builder.Services.AddScoped(p=>new InventoryDb(new DbContextOptionsBuilder<InventoryDb>().UseNpgsql(p.GetRequiredService<NpgsqlConnection>()).Options));
        builder.Services.AddScoped(p=>new PricingDb(new DbContextOptionsBuilder<PricingDb>().UseNpgsql(p.GetRequiredService<NpgsqlConnection>()).Options));
        builder.Services.AddScoped(p=>new ContentDb(new DbContextOptionsBuilder<ContentDb>().UseNpgsql(p.GetRequiredService<NpgsqlConnection>()).Options));
        builder.Services.AddScoped(p=>new ReservationDb(new DbContextOptionsBuilder<ReservationDb>().UseNpgsql(p.GetRequiredService<NpgsqlConnection>()).Options));
        builder.Services.AddScoped(p=>new CleaningTaskDb(new DbContextOptionsBuilder<CleaningTaskDb>().UseNpgsql(p.GetRequiredService<NpgsqlConnection>()).Options));
        builder.Services.AddScoped<IStayStore,StayStore>();builder.Services.AddScoped<IStayRoomOperations,StayRoomOperations>();
        builder.Services.AddScoped<IOperationalStore,OperationalStore>();
        if(stayTime is DateTimeOffset instant) builder.Services.AddScoped<IStayClock>(_=>new FixedStayClock(instant));
        else builder.Services.AddScoped<IStayClock,DatabaseStayClock>();
        builder.Services.AddScoped<IStayService>(p=>new StayCoordinator(p.GetRequiredService<NpgsqlConnection>(),
            [p.GetRequiredService<IdentityDbContext>(),p.GetRequiredService<InventoryDb>(),p.GetRequiredService<ReservationDb>(),p.GetRequiredService<CleaningTaskDb>(),p.GetRequiredService<ContentDb>(),p.GetRequiredService<ReportingDbContext>()],
            p.GetRequiredService<IIdentityFacade>(),p.GetRequiredService<IRoomsFacade>(),p.GetRequiredService<IStayRoomOperations>(),p.GetRequiredService<IPaymentReservations>(),p.GetRequiredService<IStayStore>(),
            p.GetRequiredService<IOperationalEligibility>(),p.GetRequiredService<IStayClock>(),p.GetRequiredService<IWebsiteFacade>(),p.GetRequiredService<IAuditWriter>(),p.GetRequiredService<OutboxStore>()));
        builder.Services.AddScoped(p=>new PaymentDb(new DbContextOptionsBuilder<PaymentDb>().UseNpgsql(p.GetRequiredService<NpgsqlConnection>()).Options));
        builder.Services.AddScoped(p=>new ReportingDbContext(new DbContextOptionsBuilder<ReportingDbContext>().UseNpgsql(p.GetRequiredService<NpgsqlConnection>()).Options));
        builder.Services.AddScoped<IIdentityFacade>(p=>{var store=new AuthenticationStore(p.GetRequiredService<IdentityDbContext>());
            var infra=new AuthenticationInfrastructure(p.GetRequiredService<NpgsqlConnection>(),p.GetRequiredService<IdentityDbContext>(),p.GetRequiredService<ReportingDbContext>(),p.GetRequiredService<IAuditWriter>(),p.GetRequiredService<CleaningTaskDb>());
            return new IdentityFacade(store,new SessionValidator(store),infra,infra,new PasswordHasher<Hv.Identity.Domain.HvUser>(),new WorkerTaskQuery(new WorkerCleaningTasks(p.GetRequiredService<CleaningTaskDb>())),null!);});
        builder.Services.AddScoped<IRoomsFacade>(p=>new RoomsFacade(new InventoryStore(p.GetRequiredService<InventoryDb>()),null!,null!));
        builder.Services.AddScoped<IPricingStore,PricingStore>();builder.Services.AddScoped<IQuoteRates>(p=>(PricingStore)p.GetRequiredService<IPricingStore>());
        builder.Services.AddScoped<IPricingFacade>(p=>new PricingService(p.GetRequiredService<IPricingStore>(),null!));
        builder.Services.AddScoped<IWebsiteFacade>(p=>new WebsiteFacade(new ContentStore(p.GetRequiredService<ContentDb>()),null!,null!));
        builder.Services.AddScoped<IQuoteDependencies>(p=>new QuoteDependencies(p.GetRequiredService<NpgsqlConnection>(),
            [p.GetRequiredService<InventoryDb>(),p.GetRequiredService<PricingDb>(),p.GetRequiredService<ContentDb>()],p.GetRequiredService<IRoomsFacade>(),p.GetRequiredService<IWebsiteFacade>()));
        builder.Services.AddSingleton<IQuoteToken,QuoteToken>();builder.Services.AddScoped<IQuoteFacade,QuoteService>();
        if(operationalUnavailable)builder.Services.AddScoped<IOperationalEligibility,UnknownOperationalEligibility>();
        else builder.Services.AddScoped<IOperationalEligibility,FixtureBlocks>();
        builder.Services.AddScoped<IExpiryStore,ExpiryStore>();builder.Services.AddScoped<IAuditWriter,AuditWriter>();
        builder.Services.AddScoped<IExpiryCoordinator>(p=>new ReservationExpiryCoordinator(p.GetRequiredService<NpgsqlConnection>(),
            [p.GetRequiredService<InventoryDb>(),p.GetRequiredService<ReservationDb>(),p.GetRequiredService<ReportingDbContext>()],
            p.GetRequiredService<IRoomsFacade>(),p.GetRequiredService<IExpiryStore>(),p.GetRequiredService<IAuditWriter>(),p.GetRequiredService<OutboxStore>()));
        builder.Services.AddScoped<IReservationCreateStore,ReservationCreateStore>();builder.Services.AddScoped<IReservationReadStore,ReservationReadStore>();builder.Services.AddScoped<IReservationsReader,ReservationReader>();
        builder.Services.AddScoped<IReservationIdempotency>(p=>new ReservationIdempotency(p.GetRequiredService<NpgsqlConnection>(),p.GetRequiredService<IdentityDbContext>()));
        builder.Services.AddScoped<IReservationCreationCoordinator>(p=>new ReservationCreationCoordinator(p.GetRequiredService<NpgsqlConnection>(),
            [p.GetRequiredService<IdentityDbContext>(),p.GetRequiredService<InventoryDb>(),p.GetRequiredService<PricingDb>(),p.GetRequiredService<ReservationDb>(),p.GetRequiredService<ContentDb>(),p.GetRequiredService<ReportingDbContext>()],
            p.GetRequiredService<IIdentityFacade>(),p.GetRequiredService<IRoomsFacade>(),p.GetRequiredService<IPricingFacade>(),p.GetRequiredService<IQuoteFacade>(),p.GetRequiredService<IWebsiteFacade>(),
            p.GetRequiredService<IOperationalEligibility>(),p.GetRequiredService<IExpiryStore>(),p.GetRequiredService<IAuditWriter>(),p.GetRequiredService<OutboxStore>()));
        builder.Services.AddScoped<IReservationsWriter,ReservationCreation>();
        builder.Services.AddScoped<IAvailabilityDependencies>(p=>new AvailabilityDependencies(p.GetRequiredService<NpgsqlConnection>(),
            [p.GetRequiredService<InventoryDb>(),p.GetRequiredService<ReservationDb>(),p.GetRequiredService<PricingDb>(),p.GetRequiredService<ContentDb>()],
            p.GetRequiredService<IRoomsFacade>(),p.GetRequiredService<IPricingFacade>(),p.GetRequiredService<IQuoteFacade>(),p.GetRequiredService<IOperationalEligibility>(),p.GetRequiredService<IReservationCreateStore>(),p.GetRequiredService<IExpiryStore>()));
        builder.Services.AddScoped<IReservationAvailability,ReservationAvailability>();
        builder.Services.AddScoped<IPaymentReservations,PaymentReservations>();builder.Services.AddScoped<IPaymentStore,PaymentStore>();
        builder.Services.AddScoped<ICleaningStore,CleaningStore>();builder.Services.AddScoped<IUpcomingArrivals,UpcomingArrivals>();
        builder.Services.AddScoped<ICleaningService>(p=>new CleaningCoordinator(p.GetRequiredService<NpgsqlConnection>(),
            [p.GetRequiredService<IdentityDbContext>(),p.GetRequiredService<InventoryDb>(),p.GetRequiredService<ReservationDb>(),p.GetRequiredService<CleaningTaskDb>(),p.GetRequiredService<ReportingDbContext>()],
            p.GetRequiredService<IIdentityFacade>(),p.GetRequiredService<IRoomsFacade>(),p.GetRequiredService<IStayRoomOperations>(),p.GetRequiredService<ICleaningStore>(),p.GetRequiredService<IUpcomingArrivals>(),p.GetRequiredService<IAuditWriter>(),p.GetRequiredService<OutboxStore>()));
        builder.Services.AddScoped<ICriticalIncidentQuery,FixtureIncidents>();
        builder.Services.AddScoped<ICancellationRules,CancellationPolicyRules>();
        builder.Services.AddScoped<IReservationCancellation>(p=>new CancellationCoordinator(p.GetRequiredService<NpgsqlConnection>(),
            [p.GetRequiredService<IdentityDbContext>(),p.GetRequiredService<InventoryDb>(),p.GetRequiredService<ReservationDb>(),p.GetRequiredService<PaymentDb>(),p.GetRequiredService<ContentDb>(),p.GetRequiredService<ReportingDbContext>()],
            p.GetRequiredService<IIdentityFacade>(),p.GetRequiredService<IRoomsFacade>(),p.GetRequiredService<IPaymentReservations>(),p.GetRequiredService<IPaymentStore>(),
            p.GetRequiredService<IExpiryStore>(),p.GetRequiredService<IWebsiteFacade>(),p.GetRequiredService<ICriticalIncidentQuery>(),p.GetRequiredService<ICancellationRules>(),p.GetRequiredService<IStayStore>(),p.GetRequiredService<IAuditWriter>(),p.GetRequiredService<OutboxStore>()));
        builder.Services.AddScoped<IPayments>(p=>new PaymentCoordinator(p.GetRequiredService<NpgsqlConnection>(),
            [p.GetRequiredService<IdentityDbContext>(),p.GetRequiredService<InventoryDb>(),p.GetRequiredService<ReservationDb>(),p.GetRequiredService<PaymentDb>(),p.GetRequiredService<CleaningTaskDb>(),p.GetRequiredService<ReportingDbContext>()],
            p.GetRequiredService<IIdentityFacade>(),p.GetRequiredService<IRoomsFacade>(),p.GetRequiredService<IPaymentReservations>(),p.GetRequiredService<IPaymentStore>(),
            p.GetRequiredService<IExpiryStore>(),p.GetRequiredService<IOperationalStore>(),p.GetRequiredService<IAuditWriter>(),p.GetRequiredService<OutboxStore>(),true));
        var app=builder.Build();app.UseMiddleware<ProblemDetailsMiddleware>();
        app.Use(async(h,next)=>
        {
            if(Guid.TryParse(h.Request.Headers["X-Test-Actor"],out var actor) && Guid.TryParse(h.Request.Headers["X-Test-Session"],out var session))
                h.User=new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,actor.ToString()),new Claim("hv-session-id",session.ToString()),new Claim(ClaimTypes.Role,h.Request.Headers["X-Test-Role"].ToString())],"test-fixture"));
            await next(h);
        });
        app.UseMiddleware<CsrfMiddleware>();app.UseAuthorization();
        app.MapGet("/api/v1/auth/csrf",(HttpContext h,IAntiforgery anti)=>Results.Ok(new {requestToken=anti.GetAndStoreTokens(h).RequestToken}));
        app.MapReservations();app.MapPayments();app.MapCancellation();app.MapStays();app.MapCleaning();app.MapHousekeepingCandidates();app.MapIdentityAuthentication();await app.StartAsync();
        var url=app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        return (app,new Uri(url+"/api/v1/"));
    }
}
