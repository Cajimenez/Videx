using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Common;

namespace Videx.Infrastructure.Services;

public class PayPalPaymentService : IPaymentService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger<PayPalPaymentService> _logger;

    private string BaseUrl => _config["PayPal:Mode"] == "live"
        ? "https://api-m.paypal.com"
        : "https://api-m.sandbox.paypal.com";

    private string ClientId => _config["PayPal:ClientId"] ?? throw new InvalidOperationException("PayPal:ClientId not configured.");
    private string ClientSecret => _config["PayPal:ClientSecret"] ?? throw new InvalidOperationException("PayPal:ClientSecret not configured.");
    private string PlanId => _config["PayPal:PlanId"] ?? throw new InvalidOperationException("PayPal:PlanId not configured.");
    private string ReturnUrl => _config["PayPal:ReturnUrl"] ?? "http://localhost:5173/payment/paypal/return";
    private string CancelUrl => _config["PayPal:CancelUrl"] ?? "http://localhost:5173/dashboard/subscription";
    private string BrandName => _config["PayPal:BrandName"] ?? "Videx";

    public string PaymentProvider => "PayPal";

    public PayPalPaymentService(IHttpClientFactory httpClientFactory, IConfiguration config, ILogger<PayPalPaymentService> logger)
    {
        _http = httpClientFactory.CreateClient("PayPal");
        _config = config;
        _logger = logger;
    }

    // ── OAuth2 token ──────────────────────────────────────────────────────────
    private async Task<string> GetAccessTokenAsync(CancellationToken ct)
    {
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{ClientId}:{ClientSecret}"));
        var request = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/v1/oauth2/token");
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        request.Content = new StringContent("grant_type=client_credentials", Encoding.UTF8, "application/x-www-form-urlencoded");

        var response = await _http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty("access_token").GetString()!;
    }

    // ── Create subscription ───────────────────────────────────────────────────
    public async Task<Result<PaymentSubscriptionResult>> CreateSubscriptionAsync(
        PaymentSubscriptionRequest request, CancellationToken ct = default)
    {
        try
        {
            var token = await GetAccessTokenAsync(ct);
            var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/v1/billing/subscriptions");
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            httpRequest.Headers.Add("PayPal-Request-Id", Guid.NewGuid().ToString());
            httpRequest.Headers.Add("Prefer", "return=representation");

            var nameParts = request.CustomerName.Split(' ', 2);
            var body = new
            {
                plan_id = PlanId,
                subscriber = new
                {
                    name = new
                    {
                        given_name = nameParts[0],
                        surname = nameParts.Length > 1 ? nameParts[1] : ""
                    },
                    email_address = request.CustomerEmail
                },
                application_context = new
                {
                    brand_name = BrandName,
                    locale = "en-US",
                    shipping_preference = "NO_SHIPPING",
                    user_action = "SUBSCRIBE_NOW",
                    payment_method = new { payer_selected = "PAYPAL", payee_preferred = "IMMEDIATE_PAYMENT_REQUIRED" },
                    return_url = ReturnUrl,
                    cancel_url = CancelUrl
                }
            };

            httpRequest.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
            var response = await _http.SendAsync(httpRequest, ct);

            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync(ct);
                _logger.LogError("PayPal create subscription failed: {Error}", err);
                return Result<PaymentSubscriptionResult>.Failure($"PayPal error: {response.StatusCode}");
            }

            var json = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var subscriptionId = root.GetProperty("id").GetString()!;
            string? approvalUrl = null;
            if (root.TryGetProperty("links", out var linksEl))
            {
                foreach (var link in linksEl.EnumerateArray())
                {
                    if (link.TryGetProperty("rel", out var relEl) && relEl.GetString() == "approve")
                    {
                        link.TryGetProperty("href", out var hrefEl);
                        approvalUrl = hrefEl.GetString();
                        break;
                    }
                }
            }

            _logger.LogInformation("PayPal subscription created: {SubscriptionId}", subscriptionId);
            return Result<PaymentSubscriptionResult>.Success(new PaymentSubscriptionResult(
                ExternalSubscriptionId: subscriptionId,
                ApprovalUrl: approvalUrl,
                ClientSecret: null,
                CustomerId: null
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PayPal CreateSubscription exception");
            return Result<PaymentSubscriptionResult>.Failure("Failed to create PayPal subscription.");
        }
    }

    // ── Cancel subscription ───────────────────────────────────────────────────
    public async Task<Result> CancelSubscriptionAsync(string externalSubscriptionId, CancellationToken ct = default)
    {
        try
        {
            var token = await GetAccessTokenAsync(ct);
            var request = new HttpRequestMessage(HttpMethod.Post,
                $"{BaseUrl}/v1/billing/subscriptions/{externalSubscriptionId}/cancel");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Content = new StringContent("{\"reason\":\"User requested cancellation\"}", Encoding.UTF8, "application/json");

            var response = await _http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode && response.StatusCode != System.Net.HttpStatusCode.NoContent)
            {
                var err = await response.Content.ReadAsStringAsync(ct);
                _logger.LogError("PayPal cancel failed: {Error}", err);
                return Result.Failure("PayPal cancel failed.");
            }

            _logger.LogInformation("PayPal subscription cancelled: {Id}", externalSubscriptionId);
            return Result.Success();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PayPal CancelSubscription exception");
            return Result.Failure("Failed to cancel PayPal subscription.");
        }
    }

    // ── Webhook ───────────────────────────────────────────────────────────────
    public Task<Result<WebhookEventResult>> ProcessWebhookAsync(
        string payload, string? signature, CancellationToken ct = default)
    {
        try
        {
            using var doc = JsonDocument.Parse(payload);
            var root = doc.RootElement;
            var eventType = root.GetProperty("event_type").GetString() ?? "";
            var resource = root.GetProperty("resource");

            string? subId = null;
            if (resource.TryGetProperty("id", out var idEl))
                subId = idEl.GetString();

            var isActive = eventType is "BILLING.SUBSCRIPTION.ACTIVATED" or "BILLING.SUBSCRIPTION.UPDATED";

            _logger.LogInformation("PayPal webhook: {EventType} subscription={SubId}", eventType, subId);

            return Task.FromResult(Result<WebhookEventResult>.Success(new WebhookEventResult(
                EventType: eventType,
                ExternalSubscriptionId: subId,
                ExternalCustomerId: null,
                IsActive: isActive
            )));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PayPal webhook processing failed");
            return Task.FromResult(Result<WebhookEventResult>.Failure("Webhook processing failed."));
        }
    }
}
