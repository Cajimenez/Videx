using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Videx.Application.Interfaces.Services;

namespace Videx.Infrastructure.Jobs;

/// <summary>
/// Hosted background service that:
///   1. Expires Active subscriptions whose NextBillingDate has passed (and emails the owner).
///   2. Sends expiration-warning emails to subscriptions expiring in N days (configurable).
/// Runs immediately on startup, then every 6 hours.
/// </summary>
public class SubscriptionExpirationJob : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<SubscriptionExpirationJob> _logger;

    public SubscriptionExpirationJob(
        IServiceScopeFactory scopeFactory,
        IConfiguration config,
        ILogger<SubscriptionExpirationJob> logger)
    {
        _scopeFactory = scopeFactory;
        _config       = config;
        _logger       = logger;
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
            using var scope = _scopeFactory.CreateScope();
            var subscriptionService = scope.ServiceProvider.GetRequiredService<ISubscriptionService>();

            // 1. Expire overdue subscriptions and notify owners
            var expired = await subscriptionService.ExpireOverdueSubscriptionsAsync(ct);
            if (expired > 0)
                _logger.LogInformation("SubscriptionExpirationJob: expired {Count} overdue subscription(s).", expired);
            else
                _logger.LogDebug("SubscriptionExpirationJob: no overdue subscriptions found.");

            // 2. Send expiration-warning emails
            var warningDays = int.TryParse(_config["Email:Notifications:ExpirationWarningDays"], out var d) ? d : 7;
            var warned = await subscriptionService.SendExpirationWarningsAsync(warningDays, ct);
            if (warned > 0)
                _logger.LogInformation("SubscriptionExpirationJob: sent {Count} expiration warning email(s) ({Days}-day notice).", warned, warningDays);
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
