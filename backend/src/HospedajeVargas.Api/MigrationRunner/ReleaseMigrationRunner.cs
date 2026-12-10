using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HospedajeVargas.Api.MigrationRunner;

// Invocado solo por un comando de release autorizado; nunca al iniciar el host web.
public static class ReleaseMigrationRunner
{
    public static async Task RunAsync(NpgsqlConnection connection, IReadOnlyList<DbContext> orderedContexts,
        CancellationToken cancellationToken = default)
    {
        if (orderedContexts.Count == 0) throw new InvalidOperationException("No hay contextos de migración registrados.");
        if (orderedContexts.Any(context => !context.Database.GetMigrations().Any()))
            throw new InvalidOperationException("Hay contextos sin migraciones registradas; no se ejecutó ninguna migración.");
        if (orderedContexts.Any(context => !ReferenceEquals(context.Database.GetDbConnection(), connection)))
            throw new InvalidOperationException("El migrador requiere una conexión dedicada compartida.");
        await connection.OpenAsync(cancellationToken);
        await using var acquire = new NpgsqlCommand("SELECT pg_advisory_lock(4856532026)", connection);
        await acquire.ExecuteNonQueryAsync(cancellationToken);
        try
        {
            foreach (var context in orderedContexts)
            {
                await context.Database.MigrateAsync(cancellationToken);
            }
        }
        finally
        {
            await using var release = new NpgsqlCommand("SELECT pg_advisory_unlock(4856532026)", connection);
            await release.ExecuteNonQueryAsync(CancellationToken.None);
            await connection.CloseAsync();
        }
    }
}
