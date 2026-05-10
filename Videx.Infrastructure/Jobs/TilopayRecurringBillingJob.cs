using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Videx.Application.Interfaces.Services;

namespace Videx.Infrastructure.Jobs;

/// <summary>
/// Hosted background service that processes monthly recurring billing for Tilopay subscriptions.
/// Tilopay uses card tokenization — there is no server-side scheduler on their end.
/// We store the card token and charge it ourselves on each billing cycle.
///
/// Runs every 6 hours (same cadence as SubscriptionExpirationJob).
/// Subscriptions that fail to renew are marked Expired.
/// </summary>
public class TilopayRecurringBillingJob : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TilopayRecurringBillingJob> _logger;

    public TilopayRecurringBillingJob(
        IServiceScopeFactory scopeFactory,
        ILogger<TilopayRecurringBillingJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger       = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("TilopayRecurringBillingJob started.");

        // Wait a short delay on startup so the app is fully initialised before first run
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            await RunAsync(stoppingToken);
            await Task.Delay(Interval, stoppingToken);
        }

        _logger.LogInformation("TilopayRecurringBillingJob stopping.");
    }

    private async Task RunAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var subscriptionService =
                scope.ServiceProvider.GetRequiredService<ISubscriptionService>();

            var renewed = await subscriptionService.ProcessTilopayRenewalsAsync(ct);

            if (renewed > 0)
                _logger.LogInformation(
                    "TilopayRecurringBillingJob: renewed {Count} subscription(s).", renewed);
            else
                _logger.LogDebug(
                    "TilopayRecurringBillingJob: no subscriptions due for renewal.");
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown — swallow
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "TilopayRecurringBillingJob encountered an error.");
        }
    }
}
