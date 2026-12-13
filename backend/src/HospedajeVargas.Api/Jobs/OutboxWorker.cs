using Hv.BuildingBlocks.Events;
using Npgsql;

namespace HospedajeVargas.Api.Jobs;

public interface IOutboxProducerFilter
{
    bool Accepts(OutboxProducer producer);
}

public sealed class OutboxWorker(NpgsqlDataSource dataSource, OutboxStore store,
    IEnumerable<IOutboxConsumer> consumers, ILogger<OutboxWorker> logger) : BackgroundService
{
    private readonly string owner = Guid.NewGuid().ToString("D");
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var handlers = consumers.ToArray();
        if (handlers.Length == 0) return; // No se reclaman entregas sin consumidor real registrado.
        if (handlers.GroupBy(h => h.Consumer).Any(group => group.Count() != 1))
            throw new InvalidOperationException("Solo se admite un manejador por consumidor.");
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                foreach (var producer in Enum.GetValues<OutboxProducer>())
                foreach (var handler in handlers)
                {
                    if (handler is IOutboxProducerFilter filter && !filter.Accepts(producer)) continue;
                    await using var connection = await dataSource.OpenConnectionAsync(stoppingToken);
                    var deliveries = await store.ClaimAsync(producer, handler.Consumer, connection, owner, stoppingToken);
                    await Task.WhenAll(deliveries.Select(delivery => ProcessAsync(handler, delivery, stoppingToken)));
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception) { logger.LogError("Fallo al procesar Outbox; se reintentará sin registrar datos sensibles."); }
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }

    private async Task ProcessAsync(IOutboxConsumer handler, OutboxLease lease, CancellationToken cancellationToken)
    {
        using var renewCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var renewal = RenewAsync(lease, renewCancellation.Token);
        try
        {
            await handler.ConsumeAsync(lease, cancellationToken);
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
            if (!await store.AcknowledgeAsync(lease, connection, cancellationToken))
                logger.LogWarning("ACK rechazado por lease vencido; evento {EventId}", lease.EventId);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception)
        {
            logger.LogWarning("Fallo de consumidor Outbox; evento {EventId}", lease.EventId);
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
            await store.FailAsync(lease, connection, DeliveryError.HANDLER_FAILURE, cancellationToken);
        }
        finally
        {
            await renewCancellation.CancelAsync();
            try { await renewal; } catch (OperationCanceledException) { }
        }
    }

    private async Task RenewAsync(OutboxLease lease, CancellationToken cancellationToken)
    {
        while (true)
        {
            await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
            if (!await store.RenewAsync(lease, connection, cancellationToken)) return;
        }
    }
}
