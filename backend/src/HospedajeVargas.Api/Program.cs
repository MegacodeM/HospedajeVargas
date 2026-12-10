using HospedajeVargas.Api.MigrationRunner;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using HospedajeVargas.Api.Middleware;
using Hv.BuildingBlocks.Time;
using Hv.Reporting.Contracts;
using Hv.Reporting.Infrastructure;
using Hv.BuildingBlocks.Events;
using HospedajeVargas.Api.Jobs;
using Hv.Rooms.Infrastructure.Outbox;
using Hv.Reservations.Infrastructure.Outbox;
using Hv.Billing.Infrastructure.Outbox;
using Hv.Website.Infrastructure.Outbox;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
builder.Logging.AddFilter("Microsoft.AspNetCore.Routing", LogLevel.Warning);
builder.Services.AddProblemDetails();
var migrate = args.Contains("--migrate", StringComparer.Ordinal);
var connectionString = builder.Configuration.GetConnectionString(migrate ? "Migrator" : "Database");
builder.Services.AddSingleton<IClock>(new SystemClock(TimeProvider.System));
if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Services.AddScoped(_ => new NpgsqlConnection(connectionString));
    builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
    builder.Services.AddSingleton<OutboxStore>();
    if (!migrate) builder.Services.AddHostedService<OutboxWorker>();
    builder.Services.AddScoped(provider => new ReportingDbContext(
        new DbContextOptionsBuilder<ReportingDbContext>()
            .UseNpgsql(provider.GetRequiredService<NpgsqlConnection>(), options =>
                options.MigrationsHistoryTable("__reporting_migrations", "reporting"))
            .Options));
    builder.Services.AddScoped<DbContext>(provider => provider.GetRequiredService<ReportingDbContext>());
    builder.Services.AddScoped(provider => new RoomsOutboxDbContext(new DbContextOptionsBuilder<RoomsOutboxDbContext>()
        .UseNpgsql(provider.GetRequiredService<NpgsqlConnection>(), options => options.MigrationsHistoryTable("__rooms_outbox_migrations", "rooms")).Options));
    builder.Services.AddScoped<DbContext>(provider => provider.GetRequiredService<RoomsOutboxDbContext>());
    builder.Services.AddScoped(provider => new ReservationsOutboxDbContext(new DbContextOptionsBuilder<ReservationsOutboxDbContext>()
        .UseNpgsql(provider.GetRequiredService<NpgsqlConnection>(), options => options.MigrationsHistoryTable("__reservations_outbox_migrations", "reservations")).Options));
    builder.Services.AddScoped<DbContext>(provider => provider.GetRequiredService<ReservationsOutboxDbContext>());
    builder.Services.AddScoped(provider => new BillingOutboxDbContext(new DbContextOptionsBuilder<BillingOutboxDbContext>()
        .UseNpgsql(provider.GetRequiredService<NpgsqlConnection>(), options => options.MigrationsHistoryTable("__billing_outbox_migrations", "billing")).Options));
    builder.Services.AddScoped<DbContext>(provider => provider.GetRequiredService<BillingOutboxDbContext>());
    builder.Services.AddScoped(provider => new WebsiteOutboxDbContext(new DbContextOptionsBuilder<WebsiteOutboxDbContext>()
        .UseNpgsql(provider.GetRequiredService<NpgsqlConnection>(), options => options.MigrationsHistoryTable("__website_outbox_migrations", "website")).Options));
    builder.Services.AddScoped<DbContext>(provider => provider.GetRequiredService<WebsiteOutboxDbContext>());
    builder.Services.AddScoped<IAuditWriter, AuditWriter>();
}
var app = builder.Build();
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
    await ReleaseMigrationRunner.RunAsync(connection, contexts);
    return 0;
}
app.UseMiddleware<ProblemDetailsMiddleware>();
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
