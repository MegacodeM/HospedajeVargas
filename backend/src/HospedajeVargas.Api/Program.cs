using HospedajeVargas.Api.MigrationRunner;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using HospedajeVargas.Api.Middleware;
using Hv.BuildingBlocks.Time;
using Hv.Reporting.Contracts;
using Hv.Reporting.Infrastructure;
using Hv.Reporting.Presentation;
using Hv.BuildingBlocks.Events;
using HospedajeVargas.Api.Jobs;
using Hv.Rooms.Infrastructure.Outbox;
using Hv.Rooms.Infrastructure;
using Hv.Rooms.Application;
using Hv.Rooms.Contracts;
using Hv.Rooms.Presentation;
using Hv.Reservations.Infrastructure.Outbox;
using Hv.Reservations.Infrastructure;
using Hv.Reservations.Contracts;
using Hv.Reservations.Application;
using Hv.Reservations.Presentation;
using Hv.Billing.Infrastructure.Outbox;
using Hv.Billing.Infrastructure;
using Hv.Billing.Application;
using Hv.Billing.Contracts;
using Hv.Billing.Presentation;
using Hv.Website.Infrastructure.Outbox;
using Hv.Website.Contracts;
using Hv.Website.Infrastructure;
using Hv.Website.Application;
using Hv.Website.Presentation;
using Hv.Identity.Infrastructure;
using HospedajeVargas.Api.Security;
using HospedajeVargas.Api.Orchestration;
using HospedajeVargas.Api.Caching;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.DataProtection;
using System.Security.Cryptography.X509Certificates;
using System.Security.Claims;
using System.Text.Json.Serialization;
using Hv.Identity.Application;
using Hv.Identity.Presentation;
using Hv.Identity.Domain;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Hv.Identity.Contracts;
using Hv.BuildingBlocks.Transactions;
using Hv.Notifications.Application;
using Hv.Notifications.Contracts;
using Hv.Notifications.Infrastructure;
using Hv.Notifications.Presentation;

var builder = WebApplication.CreateBuilder(args);
var trustedProxy = builder.Configuration["ReverseProxy:TrustedAddress"];
ForwardedHeadersOptions? forwardedHeaders = null;
if (!string.IsNullOrWhiteSpace(trustedProxy))
{
    if (!System.Net.IPAddress.TryParse(trustedProxy, out var proxyAddress))
        throw new InvalidOperationException("La dirección del proxy de confianza no es válida.");
    forwardedHeaders = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedProto, ForwardLimit = 1 };
    forwardedHeaders.KnownProxies.Clear();
    forwardedHeaders.KnownIPNetworks.Clear();
    forwardedHeaders.KnownProxies.Add(proxyAddress);
}
builder.Services.AddOpenApi();
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
builder.Logging.AddFilter("Microsoft.AspNetCore.Routing", LogLevel.Warning);
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow);
builder.Services.AddScoped<IPasswordHasher<HvUser>, PasswordHasher<HvUser>>();
builder.Services.AddScoped<IInitialAdministrator, InitialAdministrator>();
builder.Services.AddScoped<IUserDirectory, UserDirectory>();
builder.Services.AddScoped<ISessionValidator, SessionValidator>();
builder.Services.AddScoped<IIdentityFacade, IdentityFacade>();
builder.Services.AddScoped<IAuthenticationStore, AuthenticationStore>();
builder.Services.AddScoped<AuthenticationService>();
builder.Services.AddScoped<IWorkerTaskQuery, WorkerTaskQuery>();
builder.Services.AddAuthentication("hv-session").AddCookie("hv-session", options =>
{
    options.Cookie.Name = "__Host-hv-session";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.Path = "/";
    options.SlidingExpiration = false;
    options.Events.OnRedirectToLogin = context => { context.Response.StatusCode = 401; return Task.CompletedTask; };
    options.Events.OnRedirectToAccessDenied = context => { context.Response.StatusCode = 403; return Task.CompletedTask; };
    options.Events.OnValidatePrincipal = async context =>
    {
        if (!Guid.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var user) ||
            !Guid.TryParse(context.Principal?.FindFirstValue("hv-session-id"), out var session))
        { context.RejectPrincipal(); return; }
        var validator = context.HttpContext.RequestServices.GetRequiredService<IIdentityFacade>();
        var current = await validator.ValidateSessionAsync(user, session, context.HttpContext.RequestAborted);
        if (current is null) { context.RejectPrincipal(); return; }
        context.ReplacePrincipal(new ClaimsPrincipal(new ClaimsIdentity([
            new Claim(ClaimTypes.NameIdentifier, current.UserId.ToString()),
            new Claim("hv-session-id", current.SessionId.ToString()),
            new Claim(ClaimTypes.Role, current.Role)], "hv-session")));
    };
});
builder.Services.AddAuthorization();
builder.Services.AddHttpContextAccessor();
var keyDirectory = builder.Configuration["DataProtection:KeyDirectory"];
var keyCertificatePath = builder.Configuration["DataProtection:CertificatePath"];
var keyCertificatePassword = builder.Configuration["DataProtection:CertificatePassword"];
var protectionConfigured = !string.IsNullOrWhiteSpace(keyDirectory) &&
    !string.IsNullOrWhiteSpace(keyCertificatePath) && !string.IsNullOrEmpty(keyCertificatePassword);
if (protectionConfigured)
{
    if (!Directory.Exists(keyDirectory))
        throw new InvalidOperationException("El directorio compartido de claves Data Protection debe existir.");
    var certificates = X509CertificateLoader.LoadPkcs12CollectionFromFile(keyCertificatePath!, keyCertificatePassword);
    if (certificates.Count == 0 || certificates.Cast<X509Certificate2>().Any(c => !c.HasPrivateKey))
        throw new InvalidOperationException("Cada certificado Data Protection requiere clave privada.");
    var activeThumbprint = builder.Configuration["DataProtection:CertificateThumbprint"];
    var activeCertificates = certificates.Cast<X509Certificate2>()
        .Where(c => string.IsNullOrWhiteSpace(activeThumbprint) ||
            string.Equals(c.Thumbprint, activeThumbprint.Replace(" ", ""), StringComparison.OrdinalIgnoreCase))
        .ToArray();
    if (activeCertificates.Length != 1)
        throw new InvalidOperationException("Seleccione un único certificado Data Protection activo.");
    builder.Services.AddDataProtection().SetApplicationName("HospedajeVargas")
        .PersistKeysToFileSystem(new DirectoryInfo(keyDirectory!))
        .ProtectKeysWithCertificate(activeCertificates[0])
        .UnprotectKeysWithAnyCertificate(certificates.Cast<X509Certificate2>().ToArray());
}
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Name = "__Host-hv-csrf";
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.Path = "/";
});
var migrate = args.Contains("--migrate", StringComparer.Ordinal);
var connectionString = builder.Configuration.GetConnectionString(migrate ? "Migrator" : "Database");
builder.Services.AddSingleton<IClock>(new SystemClock(TimeProvider.System));
if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Services.AddScoped(_ => new NpgsqlConnection(connectionString));
    builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
    builder.Services.AddSingleton<OutboxStore>();
    builder.Services.AddScoped<IReportingFacade,ReportingCoordinator>();
    builder.Services.AddScoped<IRoomReportingFacts,RoomReportingFacts>();
    builder.Services.AddScoped<IReservationReportingFacts,ReservationReportingFacts>();
    builder.Services.AddScoped<ICashReportingFacts,CashReportingFactsReader>();
    builder.Services.AddSingleton<IOutboxConsumer, NotificationsConsumer>();
    builder.Services.AddScoped<INotificationsStore, NotificationsStore>();
    builder.Services.AddScoped<INotificationDelivery>(p => p.GetRequiredService<INotificationsStore>());
    builder.Services.AddScoped<INotificationsFacade, NotificationsService>();
    if (!migrate && !(builder.Environment.IsDevelopment() && args.Contains("--openapi-export", StringComparer.Ordinal))) { builder.Services.AddHostedService<OutboxWorker>(); builder.Services.AddHostedService<ReservationExpiryWorker>(); }
    builder.Services.AddScoped(provider => new IdentityDbContext(
        new DbContextOptionsBuilder<IdentityDbContext>()
            .UseNpgsql(provider.GetRequiredService<NpgsqlConnection>(), options =>
                options.MigrationsHistoryTable("__identity_migrations", "identity"))
            .Options));
    builder.Services.AddScoped<DbContext>(provider => provider.GetRequiredService<IdentityDbContext>());
    builder.Services.AddScoped(p => new NotificationsDb(new DbContextOptionsBuilder<NotificationsDb>()
        .UseNpgsql(p.GetRequiredService<NpgsqlConnection>(), o => o.MigrationsHistoryTable("__notifications_migrations", "notifications")).Options));
    builder.Services.AddScoped<DbContext>(p => p.GetRequiredService<NotificationsDb>());
    builder.Services.AddScoped(provider => new ReportingDbContext(
        new DbContextOptionsBuilder<ReportingDbContext>()
            .UseNpgsql(provider.GetRequiredService<NpgsqlConnection>(), options =>
                options.MigrationsHistoryTable("__reporting_migrations", "reporting"))
            .Options));
    builder.Services.AddScoped<DbContext>(provider => provider.GetRequiredService<ReportingDbContext>());
    builder.Services.AddScoped(provider => new RoomsOutboxDbContext(new DbContextOptionsBuilder<RoomsOutboxDbContext>()
        .UseNpgsql(provider.GetRequiredService<NpgsqlConnection>(), options => options.MigrationsHistoryTable("__rooms_outbox_migrations", "rooms")).Options));
    builder.Services.AddScoped<DbContext>(provider => provider.GetRequiredService<RoomsOutboxDbContext>());
    builder.Services.AddScoped(p => new InventoryDb(new DbContextOptionsBuilder<InventoryDb>()
        .UseNpgsql(p.GetRequiredService<NpgsqlConnection>(), o => o.MigrationsHistoryTable("__inventory_migrations","rooms")).Options));
    builder.Services.AddScoped<DbContext>(p => p.GetRequiredService<InventoryDb>());
    builder.Services.AddScoped<IInventoryTransaction>(p => new InventoryTransaction(p.GetRequiredService<NpgsqlConnection>(),
        [p.GetRequiredService<IdentityDbContext>(), p.GetRequiredService<InventoryDb>(),p.GetRequiredService<ReservationDb>(),p.GetRequiredService<CleaningTaskDb>(), p.GetRequiredService<ReportingDbContext>()],
        p.GetRequiredService<IIdentityFacade>(), p.GetRequiredService<IAuditWriter>(),p.GetRequiredService<OutboxStore>()));
    builder.Services.AddScoped<IInventoryStore, InventoryStore>();
    builder.Services.AddScoped<IOperationsBoardRooms,OperationsBoardRooms>();
    builder.Services.AddScoped<IOperationsBoardReservations,OperationsBoardReservations>();
    builder.Services.AddScoped<IOperationsBoard>(p=>new OperationsBoardCoordinator(p.GetRequiredService<NpgsqlConnection>(),
        [p.GetRequiredService<InventoryDb>(),p.GetRequiredService<CleaningTaskDb>(),p.GetRequiredService<ReservationDb>(),p.GetRequiredService<ContentDb>()],
        p.GetRequiredService<IOperationsBoardRooms>(),p.GetRequiredService<IOperationsBoardReservations>(),p.GetRequiredService<IWebsiteFacade>()));
    builder.Services.AddScoped<IOperationalStore,OperationalStore>();
    builder.Services.AddScoped<IOperationalReservationCommitments,OperationalReservationCommitments>();
    builder.Services.AddScoped<IOperationalService>(p=>new OperationalCoordinator(p.GetRequiredService<NpgsqlConnection>(),
        [p.GetRequiredService<IdentityDbContext>(),p.GetRequiredService<InventoryDb>(),p.GetRequiredService<ReservationDb>(),p.GetRequiredService<CleaningTaskDb>(),p.GetRequiredService<ReportingDbContext>()],
        p.GetRequiredService<IIdentityFacade>(),p.GetRequiredService<IRoomsFacade>(),p.GetRequiredService<IOperationalStore>(),p.GetRequiredService<ICleaningStore>(),
        p.GetRequiredService<IOperationalReservationCommitments>(),p.GetRequiredService<IExpiryStore>(),p.GetRequiredService<IAuditWriter>(),p.GetRequiredService<OutboxStore>()));
    builder.Services.AddScoped<IInventoryCommitments, ReservationInventoryCommitments>();
    builder.Services.AddScoped<IRoomsFacade, RoomsFacade>();
    builder.Services.AddScoped<ICatalogStore,CatalogStore>();
    builder.Services.AddScoped<IRoomCatalogFacade,CatalogService>();
    builder.Services.AddScoped<IPublicCatalogReader,PublicCatalogReader>();
    builder.Services.AddSingleton<IRoomMediaStore,RoomCatalogMedia>();
    builder.Services.AddScoped<ICatalogTransaction>(p=>new RoomCatalogTransaction(p.GetRequiredService<NpgsqlConnection>(),
        [p.GetRequiredService<IdentityDbContext>(),p.GetRequiredService<InventoryDb>(),p.GetRequiredService<PricingDb>(),p.GetRequiredService<ReportingDbContext>()],
        p.GetRequiredService<IIdentityFacade>(),p.GetRequiredService<IRoomsFacade>(),p.GetRequiredService<IPricingFacade>(),p.GetRequiredService<IAuditWriter>(),p.GetRequiredService<OutboxStore>()));
    builder.Services.AddScoped(provider => new ReservationsOutboxDbContext(new DbContextOptionsBuilder<ReservationsOutboxDbContext>()
        .UseNpgsql(provider.GetRequiredService<NpgsqlConnection>(), options => options.MigrationsHistoryTable("__reservations_outbox_migrations", "reservations")).Options));
    builder.Services.AddScoped<DbContext>(provider => provider.GetRequiredService<ReservationsOutboxDbContext>());
    builder.Services.AddScoped(provider => new BillingOutboxDbContext(new DbContextOptionsBuilder<BillingOutboxDbContext>()
        .UseNpgsql(provider.GetRequiredService<NpgsqlConnection>(), options => options.MigrationsHistoryTable("__billing_outbox_migrations", "billing")).Options));
    builder.Services.AddScoped<DbContext>(provider => provider.GetRequiredService<BillingOutboxDbContext>());
    builder.Services.AddScoped(p => new PricingDb(new DbContextOptionsBuilder<PricingDb>()
        .UseNpgsql(p.GetRequiredService<NpgsqlConnection>(),o=>o.MigrationsHistoryTable("__pricing_migrations","billing")).Options));
    builder.Services.AddScoped<DbContext>(p=>p.GetRequiredService<PricingDb>());
    builder.Services.AddScoped<PricingStore>();
    builder.Services.AddScoped<IPricingStore>(p=>p.GetRequiredService<PricingStore>());
    builder.Services.AddScoped<IQuoteRates>(p=>p.GetRequiredService<PricingStore>());
    builder.Services.AddScoped<IPricingFacade,PricingService>();
    builder.Services.AddScoped<IQuoteFacade,QuoteService>();
    builder.Services.AddSingleton<IQuoteToken,QuoteToken>();
    builder.Services.AddScoped<IQuoteDependencies>(p=>new QuoteDependencies(p.GetRequiredService<NpgsqlConnection>(),
        [p.GetRequiredService<InventoryDb>(),p.GetRequiredService<PricingDb>(),p.GetRequiredService<ContentDb>()],
        p.GetRequiredService<IRoomsFacade>(),p.GetRequiredService<IWebsiteFacade>()));
    builder.Services.AddScoped<IPricingTransaction>(p=>new PricingTransaction(p.GetRequiredService<NpgsqlConnection>(),
        [p.GetRequiredService<IdentityDbContext>(),p.GetRequiredService<InventoryDb>(),p.GetRequiredService<PricingDb>(),p.GetRequiredService<ReportingDbContext>()],
        p.GetRequiredService<IIdentityFacade>(),p.GetRequiredService<IAuditWriter>(),p.GetRequiredService<IRoomsFacade>(),p.GetRequiredService<OutboxStore>()));
    builder.Services.AddScoped(provider => new WebsiteOutboxDbContext(new DbContextOptionsBuilder<WebsiteOutboxDbContext>()
        .UseNpgsql(provider.GetRequiredService<NpgsqlConnection>(), options => options.MigrationsHistoryTable("__website_outbox_migrations", "website")).Options));
    builder.Services.AddScoped<DbContext>(provider => provider.GetRequiredService<WebsiteOutboxDbContext>());
    builder.Services.AddScoped(p=>new ContentDb(new DbContextOptionsBuilder<ContentDb>()
        .UseNpgsql(p.GetRequiredService<NpgsqlConnection>(),o=>o.MigrationsHistoryTable("__content_migrations","website")).Options));
    builder.Services.AddScoped<DbContext>(p=>p.GetRequiredService<ContentDb>());
    builder.Services.AddScoped(p=>new ReservationDb(new DbContextOptionsBuilder<ReservationDb>()
        .UseNpgsql(p.GetRequiredService<NpgsqlConnection>(),o=>o.MigrationsHistoryTable("__reservation_migrations","reservations")).Options));
    builder.Services.AddScoped<DbContext>(p=>p.GetRequiredService<ReservationDb>());
    builder.Services.AddScoped(p=>new CleaningTaskDb(new DbContextOptionsBuilder<CleaningTaskDb>()
        .UseNpgsql(p.GetRequiredService<NpgsqlConnection>(),o=>o.MigrationsHistoryTable("__cleaning_task_migrations","rooms")).Options));
    builder.Services.AddScoped<DbContext>(p=>p.GetRequiredService<CleaningTaskDb>());
    builder.Services.AddScoped<IStayRoomOperations,StayRoomOperations>();
    builder.Services.AddScoped<IWorkerCleaningTasks,WorkerCleaningTasks>();
    builder.Services.AddScoped<ICleaningStore,CleaningStore>();
    builder.Services.AddScoped<IUpcomingArrivals,UpcomingArrivals>();
    builder.Services.AddScoped<ICleaningService>(p=>new CleaningCoordinator(p.GetRequiredService<NpgsqlConnection>(),
        [p.GetRequiredService<IdentityDbContext>(),p.GetRequiredService<InventoryDb>(),p.GetRequiredService<ReservationDb>(),p.GetRequiredService<CleaningTaskDb>(),p.GetRequiredService<ReportingDbContext>()],
        p.GetRequiredService<IIdentityFacade>(),p.GetRequiredService<IRoomsFacade>(),p.GetRequiredService<IStayRoomOperations>(),p.GetRequiredService<ICleaningStore>(),p.GetRequiredService<IUpcomingArrivals>(),
        p.GetRequiredService<IAuditWriter>(),p.GetRequiredService<OutboxStore>()));
    builder.Services.AddScoped<IStayStore,StayStore>();
    builder.Services.AddScoped<IStayClock,DatabaseStayClock>();
    builder.Services.AddScoped<IStayService>(p=>new StayCoordinator(p.GetRequiredService<NpgsqlConnection>(),
        [p.GetRequiredService<IdentityDbContext>(),p.GetRequiredService<InventoryDb>(),p.GetRequiredService<ReservationDb>(),p.GetRequiredService<CleaningTaskDb>(),p.GetRequiredService<ContentDb>(),p.GetRequiredService<ReportingDbContext>()],
        p.GetRequiredService<IIdentityFacade>(),p.GetRequiredService<IRoomsFacade>(),p.GetRequiredService<IStayRoomOperations>(),p.GetRequiredService<IPaymentReservations>(),p.GetRequiredService<IStayStore>(),
        p.GetRequiredService<IOperationalEligibility>(),p.GetRequiredService<IStayClock>(),p.GetRequiredService<IWebsiteFacade>(),p.GetRequiredService<IAuditWriter>(),p.GetRequiredService<OutboxStore>()));
    builder.Services.AddScoped(p=>new PaymentDb(new DbContextOptionsBuilder<PaymentDb>()
        .UseNpgsql(p.GetRequiredService<NpgsqlConnection>(),o=>o.MigrationsHistoryTable("__payment_migrations","billing")).Options));
    builder.Services.AddScoped<DbContext>(p=>p.GetRequiredService<PaymentDb>());
    builder.Services.AddScoped<IPaymentReservations,PaymentReservations>();
    builder.Services.AddScoped<IPaymentStore,PaymentStore>();
    builder.Services.AddScoped<ICriticalIncidentQuery,CriticalIncidentQuery>();
    builder.Services.AddScoped<ICancellationRules,CancellationPolicyRules>();
    builder.Services.AddScoped<IReservationCancellation>(p=>new CancellationCoordinator(p.GetRequiredService<NpgsqlConnection>(),
        [p.GetRequiredService<IdentityDbContext>(),p.GetRequiredService<InventoryDb>(),p.GetRequiredService<ReservationDb>(),p.GetRequiredService<PaymentDb>(),p.GetRequiredService<ContentDb>(),p.GetRequiredService<ReportingDbContext>()],
        p.GetRequiredService<IIdentityFacade>(),p.GetRequiredService<IRoomsFacade>(),p.GetRequiredService<IPaymentReservations>(),p.GetRequiredService<IPaymentStore>(),
        p.GetRequiredService<IExpiryStore>(),p.GetRequiredService<IWebsiteFacade>(),p.GetRequiredService<ICriticalIncidentQuery>(),p.GetRequiredService<ICancellationRules>(),p.GetRequiredService<IStayStore>(),p.GetRequiredService<IAuditWriter>(),p.GetRequiredService<OutboxStore>()));
    builder.Services.AddScoped<IPayments>(p=>new PaymentCoordinator(p.GetRequiredService<NpgsqlConnection>(),
        [p.GetRequiredService<IdentityDbContext>(),p.GetRequiredService<InventoryDb>(),p.GetRequiredService<ReservationDb>(),p.GetRequiredService<PaymentDb>(),p.GetRequiredService<CleaningTaskDb>(),p.GetRequiredService<ReportingDbContext>()],
        p.GetRequiredService<IIdentityFacade>(),p.GetRequiredService<IRoomsFacade>(),p.GetRequiredService<IPaymentReservations>(),p.GetRequiredService<IPaymentStore>(),
        p.GetRequiredService<IExpiryStore>(),p.GetRequiredService<IOperationalStore>(),p.GetRequiredService<IAuditWriter>(),p.GetRequiredService<OutboxStore>(),
        builder.Configuration.GetValue<bool>("Billing:AcademicDemoEnabled")));
    builder.Services.AddScoped<IReservationReadStore,ReservationReadStore>();
    builder.Services.AddScoped<IReservationCommitments,ReservationCommitments>();
    builder.Services.AddScoped<IReservationsReader,ReservationReader>();
    builder.Services.AddScoped<IReservationCreateStore,ReservationCreateStore>();
    builder.Services.AddScoped<IReservationIdempotency>(p=>new ReservationIdempotency(p.GetRequiredService<NpgsqlConnection>(),p.GetRequiredService<IdentityDbContext>()));
    builder.Services.AddScoped<IOperationalEligibility,OperationalEligibility>();
    builder.Services.AddScoped<IReservationAvailability,ReservationAvailability>();
    builder.Services.AddScoped<IAvailabilityDependencies>(p=>new AvailabilityDependencies(p.GetRequiredService<NpgsqlConnection>(),
        [p.GetRequiredService<InventoryDb>(),p.GetRequiredService<ReservationDb>(),p.GetRequiredService<PricingDb>(),p.GetRequiredService<ContentDb>()],
        p.GetRequiredService<IRoomsFacade>(),p.GetRequiredService<IPricingFacade>(),p.GetRequiredService<IQuoteFacade>(),p.GetRequiredService<IOperationalEligibility>(),p.GetRequiredService<IReservationCreateStore>(),p.GetRequiredService<IExpiryStore>()));
    builder.Services.AddScoped<IReservationsWriter,ReservationCreation>();
    builder.Services.AddScoped<IReservationCreationCoordinator>(p=>new ReservationCreationCoordinator(p.GetRequiredService<NpgsqlConnection>(),
        [p.GetRequiredService<IdentityDbContext>(),p.GetRequiredService<InventoryDb>(),p.GetRequiredService<PricingDb>(),p.GetRequiredService<ReservationDb>(),p.GetRequiredService<ContentDb>(),p.GetRequiredService<ReportingDbContext>()],
        p.GetRequiredService<IIdentityFacade>(),p.GetRequiredService<IRoomsFacade>(),p.GetRequiredService<IPricingFacade>(),p.GetRequiredService<IQuoteFacade>(),p.GetRequiredService<IWebsiteFacade>(),
        p.GetRequiredService<IOperationalEligibility>(),p.GetRequiredService<IExpiryStore>(),p.GetRequiredService<IAuditWriter>(),p.GetRequiredService<OutboxStore>()));
    builder.Services.AddScoped<IExpiryStore,ExpiryStore>();
    builder.Services.AddScoped<IReservationExpiry,ReservationExpiry>();
    builder.Services.AddScoped<IExpiryCoordinator>(p=>new ReservationExpiryCoordinator(p.GetRequiredService<NpgsqlConnection>(),
        [p.GetRequiredService<InventoryDb>(),p.GetRequiredService<ReservationDb>(),p.GetRequiredService<ReportingDbContext>()],
        p.GetRequiredService<IRoomsFacade>(),p.GetRequiredService<IExpiryStore>(),p.GetRequiredService<IAuditWriter>(),p.GetRequiredService<OutboxStore>()));
    builder.Services.AddScoped<IContentStore,ContentStore>();
    builder.Services.AddSingleton<ICoverStore>(new CoverStore(builder.Configuration["Website:MediaDirectory"],builder.Environment.ContentRootPath));
    builder.Services.AddScoped<IWebsiteFacade,WebsiteFacade>();
    builder.Services.AddSingleton<PublicWebsiteRedis>();
    builder.Services.AddScoped<IPublicWebsiteReader,PublicWebsiteReader>();
    if (!string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("Redis")))
        builder.Services.AddSingleton<IOutboxConsumer, PublicWebsiteInvalidation>();
    builder.Services.AddScoped<IWebsiteTransaction>(p=>new WebsiteTransaction(p.GetRequiredService<NpgsqlConnection>(),
        [p.GetRequiredService<IdentityDbContext>(),p.GetRequiredService<ContentDb>(),p.GetRequiredService<ReportingDbContext>()],
        p.GetRequiredService<IIdentityFacade>(),p.GetRequiredService<IAuditWriter>(),p.GetRequiredService<OutboxStore>()));
    builder.Services.AddScoped<IAuditPersistence,AuditWriter>();
    builder.Services.AddScoped<IAuditWriter,ClassifiedAuditWriter>();
    builder.Services.AddScoped<AuthenticationInfrastructure>();
    builder.Services.AddScoped<IAuthenticationAudit>(provider => provider.GetRequiredService<AuthenticationInfrastructure>());
    builder.Services.AddScoped<IAuthenticationTransaction>(provider => provider.GetRequiredService<AuthenticationInfrastructure>());
}
var app = builder.Build();
if (args.Contains("--bootstrap-admin", StringComparer.Ordinal))
{
    var name = builder.Configuration["Identity:Bootstrap:Name"];
    var email = builder.Configuration["Identity:Bootstrap:Email"];
    var password = builder.Configuration["Identity:Bootstrap:Password"];
    if (string.IsNullOrWhiteSpace(connectionString) || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
    {
        Console.Error.WriteLine("Se requieren conexión y credenciales externas para inicializar el administrador.");
        return 1;
    }
    await using var scope = app.Services.CreateAsyncScope();
    var connection = scope.ServiceProvider.GetRequiredService<NpgsqlConnection>();
    var identity = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
    var reporting = scope.ServiceProvider.GetRequiredService<ReportingDbContext>();
    var bootstrap = scope.ServiceProvider.GetRequiredService<IInitialAdministrator>();
    var audit = scope.ServiceProvider.GetRequiredService<IAuditWriter>();
    await connection.OpenAsync();
    await SharedUnitOfWork.ExecuteAsync(connection, [identity, reporting], async ct =>
    {
        var result = await bootstrap.CreateIfAbsentAsync(name, email, password, ct);
        if (result.Created)
            await audit.AppendSuccessAsync(new AuditFacts(null, AuditRole.SYSTEM, AuditAction.IDENTITY_STAFF_CREATE, result.UserId, Guid.NewGuid()), ct);
    });
    return 0;
}
if (migrate)
{
    await using var scope = app.Services.CreateAsyncScope();
    var contexts = scope.ServiceProvider.GetServices<DbContext>().ToArray();
    if (contexts.Length == 0)
    {
        Console.Error.WriteLine("No hay contextos de migración registrados; no se ejecutó ninguna migración.");
        return 1;
    }
    if (contexts[0].Database.GetDbConnection() is not NpgsqlConnection connection)
    {
        Console.Error.WriteLine("Se requiere una conexión PostgreSQL dedicada.");
        return 1;
    }
    try
    {
        await ReleaseMigrationRunner.RunAsync(connection, contexts);
    }
    catch (NpgsqlException error) when (error.InnerException is TimeoutException)
    {
        Console.Error.WriteLine("El migrador agotó el tiempo de espera de PostgreSQL; no se confirmó el release.");
        return 1;
    }
    catch (TimeoutException)
    {
        Console.Error.WriteLine("El migrador agotó el tiempo de espera; no se confirmó el release.");
        return 1;
    }
    return 0;
}
if (forwardedHeaders is not null) app.UseForwardedHeaders(forwardedHeaders);
app.UseMiddleware<ProblemDetailsMiddleware>();
if (app.Environment.IsDevelopment())
{
    app.Use(async (context, next) =>
    {
        if (context.Request.Path.StartsWithSegments("/openapi") &&
            (context.Connection.RemoteIpAddress is null || !System.Net.IPAddress.IsLoopback(context.Connection.RemoteIpAddress)))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }
        await next(context);
    });
    app.MapOpenApi();
    app.MapGet("/openapi/routes", (IEnumerable<EndpointDataSource> sources) =>
        sources.SelectMany(source => source.Endpoints).OfType<RouteEndpoint>()
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? [])
                .Select(method => new { method, path = endpoint.RoutePattern.RawText }))
            .OrderBy(route => route.path).ThenBy(route => route.method)).ExcludeFromDescription();
}
app.Use(async (context,next) =>
{
    if (context.Request.Path.Equals("/api/v1/admin/website/cover",StringComparison.OrdinalIgnoreCase) ||
        (context.Request.Path.StartsWithSegments("/api/v1/admin/rooms") && context.Request.Path.Value!.EndsWith("/photo",StringComparison.OrdinalIgnoreCase)))
    {
        const long limit=5*1024*1024+65536; // Multipart envelope in addition to the binary limit.
        if(context.Request.ContentLength>limit) { context.Response.StatusCode=413; return; }
        var feature=context.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();
        if(feature is { IsReadOnly:false }) feature.MaxRequestBodySize=limit;
    }
    await next(context);
});
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api/v1") && (!protectionConfigured ||
        (string.IsNullOrWhiteSpace(connectionString) &&
         (context.Request.Cookies.ContainsKey("__Host-hv-session") ||
          context.Request.Path.StartsWithSegments("/api/v1/admin") ||
          (context.Request.Path.StartsWithSegments("/api/v1/auth") &&
           !context.Request.Path.Equals("/api/v1/auth/csrf", StringComparison.OrdinalIgnoreCase))))))
    {
        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        return;
    }
    await next(context);
});
app.UseAuthentication();
app.Use(async (context,next) =>
{
    await next(context);
    if(context.Response.StatusCode==StatusCodes.Status403Forbidden && !context.Items.ContainsKey("AuditRejectionRecorded") && context.Request.Path.StartsWithSegments("/api/v1") && context.Items["CorrelationId"] is Guid correlation)
    {
        var actor=Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:(Guid?)null;
        var role=Enum.TryParse<AuditRole>(context.User.FindFirstValue(ClaimTypes.Role),out var parsed)?parsed:AuditRole.ANONYMOUS;
        try
        {
            await using var scope=context.RequestServices.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope();
            var writer=scope.ServiceProvider.GetService<IAuditWriter>();
            if(writer is not null)await writer.AppendRejectionAsync(new(actor,role,AuditAction.AUTHORIZATION_DENIED,null,correlation),context.RequestAborted);
        }
        catch(Exception) when(!context.RequestAborted.IsCancellationRequested)
        { context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("AuthorizationAudit").LogWarning("No se pudo registrar rechazo {CorrelationId}",correlation); }
    }
});
app.UseMiddleware<CsrfMiddleware>();
app.UseAuthorization();
if (!string.IsNullOrWhiteSpace(connectionString))
{
    app.MapIdentityAuthentication();
    app.MapNotifications();
    app.MapReporting();
    app.MapInventory();
    app.MapRoomCatalog();
    app.MapReservations();
    app.MapCancellation();
    app.MapStays();
    app.MapHousekeepingCandidates();
    app.MapCleaning();
    app.MapOperations();
    app.MapOperationsBoard();
    app.MapPayments();
    app.MapPricing();
    app.MapWebsite();
    app.MapGet("/api/v1/admin/users", async (HttpContext context, IUserDirectory directory) =>
    {
        if (context.User.Identity?.IsAuthenticated != true) return Results.StatusCode(401);
        if (!context.User.IsInRole("ADMIN")) return Results.StatusCode(403);
        var query = context.Request.Query;
        if (query.Keys.Any(key => key is not ("page" or "pageSize" or "role" or "active")) || query.Any(pair => pair.Value.Count != 1)) return Results.BadRequest();
        if (!int.TryParse(query["page"].FirstOrDefault() ?? "1", out var page) || page < 1 ||
            !int.TryParse(query["pageSize"].FirstOrDefault() ?? "20", out var size) || size is < 1 or > 50) return Results.BadRequest();
        var role = query["role"].FirstOrDefault();
        if (role is not null && role is not ("ADMIN" or "RECEPTIONIST" or "HOUSEKEEPING" or "CUSTOMER")) return Results.BadRequest();
        bool? active = null;
        if (query.TryGetValue("active", out var activeValue)) { if (!bool.TryParse(activeValue, out var parsed)) return Results.BadRequest(); active = parsed; }
        context.Response.Headers.CacheControl = "no-store";
        return Results.Ok(await directory.ListAsync(page, size, role, active, context.RequestAborted));
    }).Produces<UserDirectoryPage>();
}
app.MapGet("/api/v1/auth/csrf", (HttpContext context, IAntiforgery antiforgery) =>
{
    context.Response.Headers.CacheControl = "no-store";
    var tokens = antiforgery.GetAndStoreTokens(context);
    return Results.Ok(new { requestToken = tokens.RequestToken });
}).Produces<CsrfTokenResponse>();
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));
app.MapGet("/health/ready", async (CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(connectionString)) return Results.StatusCode(503);
    try
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT 1", connection);
        await command.ExecuteScalarAsync(cancellationToken);
        return Results.Ok(new { status = "Ready" });
    }
    catch (Exception) when (!cancellationToken.IsCancellationRequested) { return Results.StatusCode(503); }
});
await app.RunAsync();
return 0;

internal sealed record CsrfTokenResponse(string? RequestToken);
