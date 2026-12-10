using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Hv.BuildingBlocks.Transactions;

public static class SharedUnitOfWork
{
    public static async Task ExecuteAsync(NpgsqlConnection connection, IReadOnlyCollection<DbContext> contexts,
        Func<CancellationToken, Task> work, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(contexts);
        ArgumentNullException.ThrowIfNull(work);
        if (connection.State != ConnectionState.Open) throw new InvalidOperationException("La conexión compartida debe estar abierta.");
        if (contexts.Any(context => !ReferenceEquals(context.Database.GetDbConnection(), connection)))
            throw new InvalidOperationException("Todos los contextos deben usar la misma conexión.");
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        try
        {
            foreach (var context in contexts) await context.Database.UseTransactionAsync(transaction, cancellationToken);
            await work(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
        finally
        {
            foreach (var context in contexts) await context.Database.UseTransactionAsync(null, CancellationToken.None);
        }
    }
}
