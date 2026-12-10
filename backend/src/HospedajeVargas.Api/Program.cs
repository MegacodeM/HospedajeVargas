using HospedajeVargas.Api.MigrationRunner;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Database");
var app = builder.Build();
if (args.Contains("--migrate", StringComparer.Ordinal))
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
