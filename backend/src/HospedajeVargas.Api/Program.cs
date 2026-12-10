using HospedajeVargas.Api.MigrationRunner;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using HospedajeVargas.Api.Middleware;
using Hv.BuildingBlocks.Time;
using Hv.Reporting.Contracts;
using Hv.Reporting.Infrastructure;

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
    builder.Services.AddScoped(provider => new ReportingDbContext(
        new DbContextOptionsBuilder<ReportingDbContext>()
            .UseNpgsql(provider.GetRequiredService<NpgsqlConnection>(), options =>
                options.MigrationsHistoryTable("__reporting_migrations", "reporting"))
            .Options));
    builder.Services.AddScoped<DbContext>(provider => provider.GetRequiredService<ReportingDbContext>());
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
