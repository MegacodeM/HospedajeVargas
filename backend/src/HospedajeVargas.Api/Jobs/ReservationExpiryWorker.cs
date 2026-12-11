using Hv.Reservations.Contracts;
namespace HospedajeVargas.Api.Jobs;
public sealed class ReservationExpiryWorker(IServiceScopeFactory scopes,ILogger<ReservationExpiryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while(!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope=scopes.CreateAsyncScope();var expiry=scope.ServiceProvider.GetRequiredService<IReservationExpiry>();
                await expiry.ExpireBatchAsync(stoppingToken);
            }
            catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested) {break;}
            catch(Exception ex) {logger.LogError("Fallo controlado de expiración: {Category}",ex.GetType().Name);}
            await Task.Delay(TimeSpan.FromSeconds(30),stoppingToken);
        }
    }
}
