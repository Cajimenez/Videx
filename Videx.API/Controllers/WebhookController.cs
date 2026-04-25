using Microsoft.AspNetCore.Mvc;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Enums;

namespace Videx.API.Controllers;

[ApiController]
[Route("api/v1/webhooks")]
public class WebhookController : ControllerBase
{
    private readonly IPaymentServiceFactory _factory;
    private readonly ISubscriptionService _subscriptionService;
    private readonly ILogger<WebhookController> _logger;

    public WebhookController(
        IPaymentServiceFactory factory,
        ISubscriptionService subscriptionService,
        ILogger<WebhookController> logger)
    {
        _factory = factory;
        _subscriptionService = subscriptionService;
        _logger = logger;
    }

    [HttpPost("kushki")]
    public async Task<IActionResult> Kushki(CancellationToken ct)
    {
        var payload = await new StreamReader(Request.Body).ReadToEndAsync(ct);

        var service = _factory.GetService("CreditCard");
        var result = await service.ProcessWebhookAsync(payload, null, ct);
        if (!result.IsSuccess) return BadRequest();

        await HandleWebhookEventAsync(result.Value!, ct);
        return Ok();
    }

    [HttpPost("paypal")]
    public async Task<IActionResult> PayPal(CancellationToken ct)
    {
        var payload = await new StreamReader(Request.Body).ReadToEndAsync(ct);

        var service = _factory.GetService("PayPal");
        var result = await service.ProcessWebhookAsync(payload, null, ct);
        if (!result.IsSuccess) return BadRequest();

        await HandleWebhookEventAsync(result.Value!, ct);
        return Ok();
    }

    private async Task HandleWebhookEventAsync(WebhookEventResult evt, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(evt.ExternalSubscriptionId)) return;

        var activeEvents = new[]
        {
            "BILLING.SUBSCRIPTION.ACTIVATED",
            "BILLING.SUBSCRIPTION.UPDATED",
            "kushki.subscription.approved"
        };

        var cancelEvents = new[]
        {
            "BILLING.SUBSCRIPTION.CANCELLED",
            "kushki.subscription.cancelled"
        };

        if (activeEvents.Contains(evt.EventType))
        {
            await _subscriptionService.UpdateStatusByExternalIdAsync(evt.ExternalSubscriptionId, SubscriptionStatus.Active, ct);
        }
        else if (cancelEvents.Contains(evt.EventType))
        {
            await _subscriptionService.UpdateStatusByExternalIdAsync(evt.ExternalSubscriptionId, SubscriptionStatus.Cancelled, ct);
        }
        else
        {
            _logger.LogInformation("Webhook event {EventType} not handled for subscription {SubId}", evt.EventType, evt.ExternalSubscriptionId);
        }
    }
}
