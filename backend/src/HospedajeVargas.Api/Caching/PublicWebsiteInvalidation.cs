using HospedajeVargas.Api.Jobs;
using Hv.BuildingBlocks.Events;

namespace HospedajeVargas.Api.Caching;

// El relay reclama Website únicamente: catálogo se incorporará al implementar su caché.
public sealed class PublicWebsiteInvalidation(PublicWebsiteRedis redis) : IOutboxConsumer, IOutboxProducerFilter
{
    public OutboxConsumer Consumer => OutboxConsumer.CacheInvalidation;
    public bool Accepts(OutboxProducer producer) => producer == OutboxProducer.Website;

    public async Task ConsumeAsync(OutboxLease delivery, CancellationToken cancellationToken)
    {
        if (delivery.Producer != OutboxProducer.Website || delivery.Type != OutboxEventType.PublicProjectionChanged)
            throw new InvalidOperationException("Entrega de invalidación incompatible.");
        var projection = delivery.Payload.Projection switch
        {
            ProjectionName.Website => "website",
            ProjectionName.Services => "services",
            _ => throw new InvalidOperationException("Proyección pública no habilitada.")
        };
        if (delivery.Payload.ProjectionVersion is not > 1) throw new InvalidOperationException("Versión de invalidación inválida.");
        var db = await redis.DatabaseAsync(cancellationToken) ?? throw new InvalidOperationException("Redis no configurado.");
        var key = $"hv:{redis.EnvironmentName}:{projection}:{delivery.Payload.ProjectionVersion.Value - 1}";
        await db.KeyDeleteAsync(key).WaitAsync(TimeSpan.FromMilliseconds(250), cancellationToken);
    }
}
