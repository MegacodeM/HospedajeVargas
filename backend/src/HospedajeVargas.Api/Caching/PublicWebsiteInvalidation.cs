using HospedajeVargas.Api.Jobs;
using Hv.BuildingBlocks.Events;

namespace HospedajeVargas.Api.Caching;

// Invalida claves públicas conocidas; las versiones de PostgreSQL son la autoridad.
public sealed class PublicWebsiteInvalidation(PublicWebsiteRedis redis) : IOutboxConsumer, IOutboxProducerFilter
{
    public OutboxConsumer Consumer => OutboxConsumer.CacheInvalidation;
    public bool Accepts(OutboxProducer producer) => producer is OutboxProducer.Website or OutboxProducer.Rooms or OutboxProducer.Billing;

    public async Task ConsumeAsync(OutboxLease delivery, CancellationToken cancellationToken)
    {
        if (delivery.Type != OutboxEventType.PublicProjectionChanged)
            throw new InvalidOperationException("Entrega de invalidación incompatible.");
        if (delivery.Producer is OutboxProducer.Rooms or OutboxProducer.Billing)
        {
            if (delivery.Payload.Projection != ProjectionName.Catalog || delivery.Payload.ProjectionVersion is not > 1)
                throw new InvalidOperationException("Versión de catálogo inválida.");
            var database = await redis.DatabaseAsync(cancellationToken) ?? throw new InvalidOperationException("Redis no configurado.");
            var owner = delivery.Producer == OutboxProducer.Rooms ? "rooms" : "billing";
            var index = $"hv:{redis.EnvironmentName}:catalog:{owner}-index:{delivery.Payload.ProjectionVersion.Value - 1}";
            const string script = "local keys=redis.call('SMEMBERS',KEYS[1]); for _,key in ipairs(keys) do redis.call('DEL',key) end; redis.call('DEL',KEYS[1]); return #keys";
            await database.ScriptEvaluateAsync(script, [index]).WaitAsync(TimeSpan.FromMilliseconds(250), cancellationToken);
            return;
        }
        if (delivery.Producer != OutboxProducer.Website) throw new InvalidOperationException("Productor incompatible.");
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
