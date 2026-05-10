using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Common;

namespace Videx.Infrastructure.Services;

/// <summary>
/// 2Checkout (Verifone) payment service using the ConvertPlus hosted checkout flow.
/// Flow:
///   1. CreateSubscriptionAsync  → builds the ConvertPlus redirect URL (no API call).
///   2. User pays on 2Checkout's page and is redirected back with ?order_ref=…&videx_sub_id=…
///   3. Frontend calls POST /api/v1/subscription/2checkout/confirm to activate the subscription.
///   4. IPN webhooks (POST /api/v1/webhooks/2checkout) keep status in sync.
/// </summary>
public class TwoCheckoutPaymentService : IPaymentService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger<TwoCheckoutPaymentService> _logger;

    private string MerchantCode => _config["TwoCheckout:MerchantCode"]
        ?? throw new InvalidOperationException("TwoCheckout:MerchantCode not configured.");

    private string SecretKey => _config["TwoCheckout:SecretKey"]
        ?? throw new InvalidOperationException("TwoCheckout:SecretKey not configured.");

    private string ProductCode => _config["TwoCheckout:ProductCode"]
        ?? throw new InvalidOperationException("TwoCheckout:ProductCode not configured.");

    private string ReturnUrl => _config["TwoCheckout:ReturnUrl"]
        ?? "http://localhost:5173/payment/2checkout/return";

    private string CancelUrl => _config["TwoCheckout:CancelUrl"]
        ?? "http://localhost:5173/dashboard/subscription";

    private const string ApiBaseUrl      = "https://api.2checkout.com/rest/6.0";
    private const string CheckoutBaseUrl = "https://secure.2checkout.com/checkout/buy";

    public string PaymentProvider => "2Checkout";

    public TwoCheckoutPaymentService(
        IHttpClientFactory httpClientFactory,
        IConfiguration config,
        ILogger<TwoCheckoutPaymentService> logger)
    {
        _http   = httpClientFactory.CreateClient("TwoCheckout");
        _config = config;
        _logger = logger;
    }

    // ── REST API auth ─────────────────────────────────────────────────────────

    /// <summary>
    /// Builds the X-Avangate-Authentication header value required by the 2Checkout REST API.
    /// Format: code="{merchantCode}" date="{utcDate}" hmac="{hmacSha256}"
    /// </summary>
    private string BuildAuthHeader()
    {
        var date = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var stringToSign = $"{MerchantCode}{date}";
        var hmac = ComputeHmacSha256(stringToSign, SecretKey);
        return $"code=\"{MerchantCode}\" date=\"{date}\" hmac=\"{hmac}\"";
    }

    private static string ComputeHmacSha256(string data, string key)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    // ── Create subscription (build redirect URL) ──────────────────────────────

    public Task<Result<PaymentSubscriptionResult>> CreateSubscriptionAsync(
        PaymentSubscriptionRequest request, CancellationToken ct = default)
    {
        try
        {
            // Embed our internal subscription ID so we can activate it on return
            var returnUrlWithId = request.InternalSubscriptionId.HasValue
                ? $"{ReturnUrl}?videx_sub_id={request.InternalSubscriptionId.Value}"
                : ReturnUrl;

            var query = HttpUtility.ParseQueryString(string.Empty);
            query["sid"]              = MerchantCode;
            query["product_id"]       = ProductCode;
            query["qty"]              = "1";
            query["return-url"]       = returnUrlWithId;
            query["return-type"]      = "redirect";
            // x_receipt_link_url is the legacy/additional receipt redirect used by some 2CO configurations
            query["x_receipt_link_url"] = returnUrlWithId;

            var approvalUrl = $"{CheckoutBaseUrl}?{query}";

            _logger.LogInformation(
                "2Checkout checkout URL built for internal subscription {SubId}",
                request.InternalSubscriptionId);

            // ExternalSubscriptionId is "PENDING" until the user completes payment and we call ConfirmTwoCheckoutAsync
            return Task.FromResult(Result<PaymentSubscriptionResult>.Success(new PaymentSubscriptionResult(
                ExternalSubscriptionId: "PENDING",
                ApprovalUrl: approvalUrl,
                ClientSecret: null,
                CustomerId: null
            )));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "2Checkout CreateSubscription exception");
            return Task.FromResult(
                Result<PaymentSubscriptionResult>.Failure("Failed to build 2Checkout checkout URL."));
        }
    }

    // ── Cancel subscription ───────────────────────────────────────────────────

    public async Task<Result> CancelSubscriptionAsync(string externalSubscriptionId, CancellationToken ct = default)
    {
        // "PENDING" means the user never finished payment — nothing to cancel on the 2CO side
        if (string.IsNullOrEmpty(externalSubscriptionId) ||
            externalSubscriptionId.Equals("PENDING", StringComparison.OrdinalIgnoreCase))
        {
            return Result.Success();
        }

        try
        {
            var request = new HttpRequestMessage(HttpMethod.Put,
                $"{ApiBaseUrl}/subscriptions/{externalSubscriptionId}/stop/");
            request.Headers.Add("X-Avangate-Authentication", BuildAuthHeader());
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var response = await _http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync(ct);
                _logger.LogError("2Checkout cancel subscription failed ({Status}): {Error}",
                    response.StatusCode, err);
                return Result.Failure("2Checkout cancel failed.");
            }

            _logger.LogInformation("2Checkout subscription stopped: {Id}", externalSubscriptionId);
            return Result.Success();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "2Checkout CancelSubscription exception");
            return Result.Failure("Failed to cancel 2Checkout subscription.");
        }
    }

    // ── IPN webhook ───────────────────────────────────────────────────────────

    /// <summary>
    /// Parses a 2Checkout IPN notification (application/x-www-form-urlencoded).
    /// Key fields: MESSAGE_TYPE, SUBSCRIPTION_CODE (or REFNO as fallback).
    /// </summary>
    public Task<Result<WebhookEventResult>> ProcessWebhookAsync(
        string payload, string? signature, CancellationToken ct = default)
    {
        try
        {
            var data = HttpUtility.ParseQueryString(payload);

            var messageType      = data["MESSAGE_TYPE"]      ?? string.Empty;
            var subscriptionCode = data["SUBSCRIPTION_CODE"] ?? data["REFNO"] ?? string.Empty;

            var isActive = messageType is
                "ORDER_CREATED"           or
                "SUBSCRIPTION_RENEWED"    or
                "SUBSCRIPTION_REACTIVATED";

            _logger.LogInformation(
                "2Checkout IPN received: {MessageType} subscription={SubCode}",
                messageType, subscriptionCode);

            return Task.FromResult(Result<WebhookEventResult>.Success(new WebhookEventResult(
                EventType: messageType,
                ExternalSubscriptionId: subscriptionCode,
                ExternalCustomerId: null,
                IsActive: isActive
            )));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "2Checkout IPN processing failed");
            return Task.FromResult(
                Result<WebhookEventResult>.Failure("Webhook processing failed."));
        }
    }
}
