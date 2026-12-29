using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Sehatak.Application.Modules.WhatsApp;

/// <summary>Looks for due messages every minute. It runs only when the platform's app at Meta is set up.</summary>
public class WhatsAppBackgroundService(IServiceScopeFactory scopes, ILogger<WhatsAppBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IWhatsAppNotifier>().SendDueAsync(stoppingToken);
            }
            catch (Exception e) when (e is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                logger.LogError(e, "The WhatsApp messages of this minute failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
