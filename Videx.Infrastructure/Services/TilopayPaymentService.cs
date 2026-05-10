using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Common;

namespace Videx.Infrastructure.Services;

/// <summary>
/// Tilopay payment service (Costa Rica-native gateway).
///
/// Flow:
///   1. CreateSubscriptionAsync  → logs in, calls processPayment, returns hosted checkout URL.
///   2. User pays on Tilopay's page and is redirected back with
///      ?tpt=…&code=1&crd=TOKEN&OrderHash=…&order=ORDER&videx_sub_id=UUID
///   3. Frontend calls POST /api/v1/subscription/tilopay/confirm.
///      Backend stores the card token (crd) in ExternalSubscriptionId for recurring billing.
///   4. TilopayRecurringBillingJob calls ChargeStoredCardAsync each billing cycle.
///   5. IPN webhooks (POST /api/v1/webhooks/tilopay) keep status in sync.
/// </summary>
public class TilopayPaymentService : IPaymentService
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<TilopayPaymentService> _logger;

    private string ApiUser         => _config["Tilopay:ApiUser"]         ?? throw new InvalidOperationException("Tilopay:ApiUser not configured.");
    private string ApiPassword     => _config["Tilopay:ApiPassword"]     ?? throw new InvalidOperationException("Tilopay:ApiPassword not configured.");
    private string IntegrationKey  => _config["Tilopay:IntegrationKey"]  ?? throw new InvalidOperationException("Tilopay:IntegrationKey not configured.");
    private string ReturnUrl       => _config["Tilopay:ReturnUrl"]       ?? "http://localhost:5173/payment/tilopay/return";
    private string CancelUrl       => _config["Tilopay:CancelUrl"]       ?? "http://localhost:5173/dashboard/subscription";

    private const string BaseUrl = "https://app.tilopay.com/api/v1";

    public string PaymentProvider => "Tilopay";

    public TilopayPaymentService(
        IHttpClientFactory httpFactory,
        IConfiguration config,
        ILogger<TilopayPaymentService> logger)
    {
        _httpFactory = httpFactory;
        _config      = config;
        _logger      = logger;
    }

    // ── Auth ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Logs in to the Tilopay API and returns a short-lived Bearer token.
    /// Tilopay does not publish a token lifetime — we re-login per request batch.
    /// </summary>
    private async Task<string> GetAccessTokenAsync(HttpClient http, CancellationToken ct)
    {
        var body = JsonSerializer.Serialize(new { email = ApiUser, password = ApiPassword });
        var response = await http.PostAsync(
            $"{BaseUrl}/login",
            new StringContent(body, Encoding.UTF8, "application/json"), ct);

        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty("access_token").GetString()!;
    }

    // ── Create subscription (hosted checkout) ─────────────────────────────────

    public async Task<Result<PaymentSubscriptionResult>> CreateSubscriptionAsync(
        PaymentSubscriptionRequest request, CancellationToken ct = default)
    {
        try
        {
            using var http = _httpFactory.CreateClient("Tilopay");
            var token = await GetAccessTokenAsync(http, ct);

            http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("bearer", token);

            // Embed our subscription ID in the return URL so we can activate it on return
            var returnUrlWithId = request.InternalSubscriptionId.HasValue
                ? $"{ReturnUrl}?videx_sub_id={request.InternalSubscriptionId.Value}"
                : ReturnUrl;

            // orderNumber = our subscription ID — echoed back in return URL and IPN
            var orderNumber = request.InternalSubscriptionId?.ToString()
                              ?? Guid.NewGuid().ToString();

            var nameParts    = request.CustomerName.Split(' ', 2);
            var firstName    = nameParts[0];
            var lastName     = nameParts.Length > 1 ? nameParts[1] : firstName;

            var body = new
            {
                key         = IntegrationKey,
                amount      = request.Amount,
                currency    = request.Currency,
                orderNumber = orderNumber,
                capture     = 1,
                redirect    = returnUrlWithId,
                cancelUrl   = CancelUrl,
                billFirstName = firstName,
                billLastName  = lastName,
                billEmail     = request.CustomerEmail
            };

            var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/processPayment")
            {
                Content = new StringContent(
                    JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
            };

            var response = await http.SendAsync(httpRequest, ct);

            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync(ct);
                _logger.LogError("Tilopay processPayment failed ({Status}): {Error}",
                    response.StatusCode, err);
                return Result<PaymentSubscriptionResult>.Failure(
                    $"Tilopay error: {response.StatusCode}");
            }

            var json = await response.Content.ReadAsStringAsync(ct);
            _logger.LogDebug("Tilopay processPayment response: {Json}", json);

            using var doc  = JsonDocument.Parse(json);
            var root        = doc.RootElement;

            // Tilopay returns the hosted checkout URL — field name is "url"
            string? approvalUrl = null;
            foreach (var field in new[] { "url", "redirect", "checkout_url", "paymentUrl" })
            {
                if (root.TryGetProperty(field, out var el))
                {
                    approvalUrl = el.GetString();
                    if (!string.IsNullOrEmpty(approvalUrl)) break;
                }
            }

            if (string.IsNullOrEmpty(approvalUrl))
            {
                _logger.LogError("Tilopay processPayment response had no redirect URL. Body: {Json}", json);
                return Result<PaymentSubscriptionResult>.Failure(
                    "Tilopay did not return a checkout URL.");
            }

            _logger.LogInformation(
                "Tilopay checkout URL created for subscription {SubId}", orderNumber);

            // ExternalSubscriptionId = "PENDING" until the user pays and we store the card token
            return Result<PaymentSubscriptionResult>.Success(new PaymentSubscriptionResult(
                ExternalSubscriptionId: "PENDING",
                ApprovalUrl: approvalUrl,
                ClientSecret: null,
                CustomerId: null
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Tilopay CreateSubscription exception");
            return Result<PaymentSubscriptionResult>.Failure(
                "Failed to create Tilopay checkout session.");
        }
    }

    // ── Recurring charge ──────────────────────────────────────────────────────

    /// <summary>
    /// Charges a stored card token (from the initial payment's crd param).
    /// Called by TilopayRecurringBillingJob on each billing cycle.
    /// Returns the Tilopay transaction/order ID on success.
    /// </summary>
    public async Task<Result<string>> ChargeStoredCardAsync(
        string cardToken, decimal amount, string currency, string orderNumber,
        CancellationToken ct = default)
    {
        try
        {
            using var http = _httpFactory.CreateClient("Tilopay");
            var token = await GetAccessTokenAsync(http, ct);

            http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("bearer", token);

            var body = new
            {
                key         = IntegrationKey,
                amount      = amount,
                card        = cardToken,
                orderNumber = orderNumber,
                capture     = 1
            };

            var response = await http.PostAsync(
                $"{BaseUrl}/processRecurrentPayment",
                new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json"),
                ct);

            var json = await response.Content.ReadAsStringAsync(ct);
            _logger.LogDebug("Tilopay processRecurrentPayment response: {Json}", json);

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            // code == 1 means approved
            var code = string.Empty;
            if (root.TryGetProperty("code", out var codeEl))
                code = codeEl.ValueKind == JsonValueKind.Number
                    ? codeEl.GetInt32().ToString()
                    : codeEl.GetString() ?? string.Empty;

            if (code != "1")
            {
                var desc = root.TryGetProperty("description", out var dEl) ? dEl.GetString() : "declined";
                _logger.LogWarning(
                    "Tilopay recurring charge declined for order {Order}: {Desc}", orderNumber, desc);
                return Result<string>.Failure($"Charge declined: {desc}");
            }

            var tpt = root.TryGetProperty("tpt", out var tEl) ? tEl.GetString() ?? orderNumber : orderNumber;
            _logger.LogInformation(
                "Tilopay recurring charge succeeded: order={Order} tpt={Tpt}", orderNumber, tpt);
            return Result<string>.Success(tpt);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Tilopay ChargeStoredCard exception for order {Order}", orderNumber);
            return Result<string>.Failure("Tilopay recurring charge failed.");
        }
    }

    // ── Cancel ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Tilopay doesn't maintain a server-side subscription — cancelling means
    /// we stop charging the stored card. Nothing to call on the API.
    /// </summary>
    public Task<Result> CancelSubscriptionAsync(
        string externalSubscriptionId, CancellationToken ct = default)
    {
        _logger.LogInformation(
            "Tilopay subscription cancel requested (card token {Token}) — no API call needed.",
            externalSubscriptionId?[..Math.Min(8, externalSubscriptionId?.Length ?? 0)]);
        return Task.FromResult(Result.Success());
    }

    // ── IPN webhook ───────────────────────────────────────────────────────────

    /// <summary>
    /// Parses a Tilopay IPN notification (JSON body).
    /// Key fields: orderNumber (our subscription ID), code (1=approved).
    /// </summary>
    public Task<Result<WebhookEventResult>> ProcessWebhookAsync(
        string payload, string? signature, CancellationToken ct = default)
    {
        try
        {
            using var doc = JsonDocument.Parse(payload);
            var root = doc.RootElement;

            // orderNumber = "{subscriptionId}" or "{subscriptionId}-R{timestamp}"
            var orderNumber = root.TryGetProperty("orderNumber", out var onEl)
                ? onEl.GetString() ?? string.Empty
                : string.Empty;

            // Extract subscription ID prefix (first 36 chars = UUID)
            var subIdStr = orderNumber.Length >= 36 ? orderNumber[..36] : orderNumber;

            var codeRaw = string.Empty;
            if (root.TryGetProperty("code", out var codeEl))
                codeRaw = codeEl.ValueKind == JsonValueKind.Number
                    ? codeEl.GetInt32().ToString()
                    : codeEl.GetString() ?? string.Empty;

            var isApproved = codeRaw == "1";

            _logger.LogInformation(
                "Tilopay IPN: order={Order} code={Code} approved={Ok}",
                orderNumber, codeRaw, isApproved);

            return Task.FromResult(Result<WebhookEventResult>.Success(new WebhookEventResult(
                EventType: isApproved ? "PAYMENT_APPROVED" : "PAYMENT_DECLINED",
                ExternalSubscriptionId: subIdStr,   // subscription UUID string
                ExternalCustomerId: null,
                IsActive: isApproved
            )));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Tilopay IPN processing failed");
            return Task.FromResult(
                Result<WebhookEventResult>.Failure("Tilopay webhook processing failed."));
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Validates the OrderHash returned by Tilopay on the redirect URL.
    /// HMAC-SHA256 over: orderId + amount + currency + tpt + code + auth + email
    /// </summary>
    public static bool ValidateOrderHash(
        string integrationKey,
        string orderId, string amount, string currency,
        string tpt, string code, string auth, string email,
        string receivedHash)
    {
        var data = $"{orderId}{amount}{currency}{tpt}{code}{auth}{email}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(integrationKey));
        var computed = Convert.ToHexString(
            hmac.ComputeHash(Encoding.UTF8.GetBytes(data))).ToLowerInvariant();
        return string.Equals(computed, receivedHash, StringComparison.OrdinalIgnoreCase);
    }
}
