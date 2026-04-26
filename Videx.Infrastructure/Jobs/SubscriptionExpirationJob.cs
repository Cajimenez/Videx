using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Videx.Application.Interfaces.Services;

namespace Videx.Infrastructure.Jobs;

/// <summary>
/// Hosted background service that periodically expires Active subscriptions
/// whose NextBillingDate has passed and no renewal payment has been received.
/// Runs immediately on startup, then every 6 hours.
/// </summary>
public class SubscriptionExpirationJob : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SubscriptionExpirationJob> _logger;

    public SubscriptionExpirationJob(
        IServiceScopeFactory scopeFactory,
        ILogger<SubscriptionExpirationJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("SubscriptionExpirationJob started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            await RunAsync(stoppingToken);
            await Task.Delay(Interval, stoppingToken);
        }

        _logger.LogInformation("SubscriptionExpirationJob stopping.");
    }

    private async Task RunAsync(CancellationToken ct)
    {
        try
        {
            // Use a new scope so we get a fresh DbContext (BackgroundService lives as Singleton)
            using var scope = _scopeFactory.CreateScope();
            var subscriptionService = scope.ServiceProvider.GetRequiredService<ISubscriptionService>();

            var expired = await subscriptionService.ExpireOverdueSubscriptionsAsync(ct);

            if (expired > 0)
                _logger.LogInformation("SubscriptionExpirationJob: expired {Count} overdue subscription(s).", expired);
            else
                _logger.LogDebug("SubscriptionExpirationJob: no overdue subscriptions found.");
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown — swallow
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SubscriptionExpirationJob encountered an error.");
        }
    }
}
