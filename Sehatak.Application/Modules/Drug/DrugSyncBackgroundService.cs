using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Sehatak.Application.Modules.Drug;

/// <summary>Updates the shared drug list from the online source. A failed update is tried again an hour later.</summary>
public class DrugSyncBackgroundService(IServiceScopeFactory scopes, ILogger<DrugSyncBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var importService = scope.ServiceProvider.GetRequiredService<IDrugImportService>();
                if (!await importService.IsSourceDueAsync()) continue;

                var result = await importService.ImportFromSourceAsync();
                logger.LogInformation("The drug list was updated: {Added} added, {Updated} updated, {Rejected} rejected",
                    result.Added, result.Updated, result.Rejected);
            }
            catch (Exception e) when (e is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                logger.LogError(e, "The drug list couldn't be updated");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
