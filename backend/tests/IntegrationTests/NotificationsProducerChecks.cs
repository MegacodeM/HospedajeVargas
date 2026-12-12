using HospedajeVargas.Api.Orchestration;
using Hv.BuildingBlocks.Events;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace Hv.IntegrationTests;
internal static class NotificationsProducerChecks
{
    public static async Task DeliverReservationEventsAsync(WebApplication app, string db, Guid resource, Guid recipient)
    {
        await using var connection=new NpgsqlConnection(db); await connection.OpenAsync();
        var outbox=new OutboxStore(); var consumer=new NotificationsConsumer(app.Services.GetRequiredService<IServiceScopeFactory>());
        var deliveries=await outbox.ClaimAsync(OutboxProducer.Reservations,OutboxConsumer.Notifications,connection,Guid.NewGuid().ToString());
        Assert.Contains(deliveries,x=>x.ResourceId==resource && x.Type==OutboxEventType.ReservationExpired);
        foreach(var delivery in deliveries)
        { await consumer.ConsumeAsync(delivery,default); Assert.True(await outbox.AcknowledgeAsync(delivery,connection)); }
        await using var command=new NpgsqlCommand("SELECT count(*) FROM notifications.notifications WHERE resource_id=@resource AND recipient_id=@recipient AND kind='RESERVATION_EXPIRED'",connection);
        command.Parameters.AddWithValue("resource",resource); command.Parameters.AddWithValue("recipient",recipient);
        Assert.Equal(1L,await command.ExecuteScalarAsync());
    }
}
