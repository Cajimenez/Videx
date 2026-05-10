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

    /// <summary>
    /// Receives 2Checkout IPN (Instant Payment Notification) callbacks.
    /// 2Checkout sends form-encoded POST requests for order/subscription events.
    /// Must respond 200 OK quickly; actual processing is fire-and-forget for IPN retries.
    /// </summary>
    [HttpPost("2checkout")]
    public async Task<IActionResult> TwoCheckout(CancellationToken ct)
    {
        // IPN body is application/x-www-form-urlencoded
        string payload;
        using (var reader = new StreamReader(Request.Body, leaveOpen: true))
            payload = await reader.ReadToEndAsync(ct);

        _logger.LogInformation("2Checkout IPN received, length={Len}", payload.Length);

        var service = _factory.GetService("2Checkout");
        var result = await service.ProcessWebhookAsync(payload, null, ct);
        if (!result.IsSuccess)
        {
            _logger.LogWarning("2Checkout IPN parsing failed: {Error}", result.Error);
            // Still return 200 so 2Checkout doesn't keep retrying a bad payload
            return Ok();
        }

        await HandleTwoCheckoutEventAsync(result.Value!, ct);
        return Ok();
    }

    /// <summary>
    /// Receives Tilopay IPN callbacks (JSON body).
    /// ExternalSubscriptionId in the event result is our internal subscription UUID (string).
    /// </summary>
    [HttpPost("tilopay")]
    public async Task<IActionResult> Tilopay(CancellationToken ct)
    {
        string payload;
        using (var reader = new StreamReader(Request.Body))
            payload = await reader.ReadToEndAsync(ct);

        _logger.LogInformation("Tilopay IPN received, length={Len}", payload.Length);

        var service = _factory.GetService("Tilopay");
        var result  = await service.ProcessWebhookAsync(payload, null, ct);
        if (!result.IsSuccess)
        {
            _logger.LogWarning("Tilopay IPN parsing failed: {Error}", result.Error);
            return Ok(); // Return 200 so Tilopay doesn't keep retrying
        }

        var evt = result.Value!;
        if (!string.IsNullOrEmpty(evt.ExternalSubscriptionId)
            && Guid.TryParse(evt.ExternalSubscriptionId, out var subId))
        {
            var status = evt.IsActive
                ? SubscriptionStatus.Active
                : SubscriptionStatus.Expired;

            await _subscriptionService.UpdateStatusByIdAsync(subId, status, ct);
        }

        return Ok();
    }

    private async Task HandleTwoCheckoutEventAsync(WebhookEventResult evt, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(evt.ExternalSubscriptionId)) return;

        switch (evt.EventType)
        {
            case "ORDER_CREATED":
            case "SUBSCRIPTION_RENEWED":
            case "SUBSCRIPTION_REACTIVATED":
                await _subscriptionService.UpdateStatusByExternalIdAsync(
                    evt.ExternalSubscriptionId, SubscriptionStatus.Active, ct);
                break;

            case "SUBSCRIPTION_CANCELLED":
            case "SUBSCRIPTION_EXPIRED":
                await _subscriptionService.UpdateStatusByExternalIdAsync(
                    evt.ExternalSubscriptionId, SubscriptionStatus.Cancelled, ct);
                break;

            default:
                _logger.LogInformation(
                    "2Checkout IPN event {EventType} not handled for subscription {SubCode}",
                    evt.EventType, evt.ExternalSubscriptionId);
                break;
        }
    }

    private async Task HandleWebhookEventAsync(WebhookEventResult evt, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(evt.ExternalSubscriptionId)) return;

        var activeEvents = new[]
        {
            "BILLING.SUBSCRIPTION.ACTIVATED",
            "BILLING.SUBSCRIPTION.UPDATED"
        };

        var cancelEvents = new[]
        {
            "BILLING.SUBSCRIPTION.CANCELLED"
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
