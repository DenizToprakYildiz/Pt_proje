using Microsoft.Extensions.Hosting;

namespace MvcProjem.Services;

public sealed class StoreMaintenanceService(StoreService store) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
            store.PurgeExpiredTrash();
    }
}
