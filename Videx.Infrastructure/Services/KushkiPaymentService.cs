using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Common;

namespace Videx.Infrastructure.Services;

public class KushkiPaymentService : IPaymentService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger<KushkiPaymentService> _logger;

    private string PrivateKey => _config["Kushki:PrivateKey"]
        ?? throw new InvalidOperationException("Kushki:PrivateKey not configured.");
    private string Currency => _config["Plan:Currency"] ?? "USD";
    private bool InTestEnvironment => bool.Parse(_config["Kushki:InTestEnvironment"] ?? "true");

    private string ApiBase => InTestEnvironment
        ? "https://api-uat.kushkipagos.com"
        : "https://api.kushkipagos.com";

    public string PaymentProvider => "CreditCard";

    public KushkiPaymentService(
        IHttpClientFactory httpClientFactory,
        IConfiguration config,
        ILogger<KushkiPaymentService> logger)
    {
        _http = httpClientFactory.CreateClient("Kushki");
        _config = config;
        _logger = logger;
    }

    // ── Create subscription ───────────────────────────────────────────────────
    public async Task<Result<PaymentSubscriptionResult>> CreateSubscriptionAsync(
        PaymentSubscriptionRequest request, CancellationToken ct = default)
    {
        try
        {
            var nameParts = request.CustomerName.Split(' ', 2);

            var body = new
            {
                token = request.PaymentMethodId,
                amount = new
                {
                    subtotalIva = 0,
                    subtotalIva0 = request.Amount,
                    ice = 0,
                    iva = 0,
                    currency = Currency
                },
                planName = request.Description,
                periodicity = "monthly",
                contactDetails = new
                {
                    firstName = nameParts[0],
                    lastName = nameParts.Length > 1 ? nameParts[1] : "",
                    email = request.CustomerEmail,
                    phoneNumber = ""
                },
                startDate = DateTime.UtcNow.ToString("yyyy-MM-dd")
            };

            var req = new HttpRequestMessage(HttpMethod.Post, $"{ApiBase}/subscriptions/v1/card");
            req.Headers.Add("Private-Merchant-Id", PrivateKey);
            req.Content = new StringContent(
                JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            var response = await _http.SendAsync(req, ct);
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync(ct);
                _logger.LogError("Kushki create subscription failed: {Error}", err);
                return Result<PaymentSubscriptionResult>.Failure($"Kushki error: {response.StatusCode}");
            }

            var json = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            var subscriptionId = doc.RootElement.GetProperty("subscriptionId").GetString()!;

            _logger.LogInformation("Kushki subscription created: {Id}", subscriptionId);

            return Result<PaymentSubscriptionResult>.Success(new PaymentSubscriptionResult(
                ExternalSubscriptionId: subscriptionId,
                ApprovalUrl: null,      // No redirect — inline flow
                ClientSecret: null,
                CustomerId: null
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Kushki CreateSubscription exception");
            return Result<PaymentSubscriptionResult>.Failure("Failed to create Kushki subscription.");
        }
    }

    // ── Cancel subscription ───────────────────────────────────────────────────
    public async Task<Result> CancelSubscriptionAsync(
        string externalSubscriptionId, CancellationToken ct = default)
    {
        try
        {
            var req = new HttpRequestMessage(HttpMethod.Delete,
                $"{ApiBase}/subscriptions/v1/card/{externalSubscriptionId}");
            req.Headers.Add("Private-Merchant-Id", PrivateKey);

            var response = await _http.SendAsync(req, ct);
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync(ct);
                _logger.LogError("Kushki cancel failed: {Error}", err);
                return Result.Failure("Kushki cancel failed.");
            }

            _logger.LogInformation("Kushki subscription cancelled: {Id}", externalSubscriptionId);
            return Result.Success();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Kushki CancelSubscription exception");
            return Result.Failure("Failed to cancel Kushki subscription.");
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

            string? subscriptionId = root.TryGetProperty("subscriptionId", out var subEl)
                ? subEl.GetString() : null;
            string? status = root.TryGetProperty("status", out var statusEl)
                ? statusEl.GetString() : null;

            var isActive = status?.ToLower() == "approved";
            var eventType = isActive
                ? "kushki.subscription.approved"
                : "kushki.subscription.cancelled";

            _logger.LogInformation("Kushki webhook: {Status} id={Id}", status, subscriptionId);

            return Task.FromResult(Result<WebhookEventResult>.Success(new WebhookEventResult(
                EventType: eventType,
                ExternalSubscriptionId: subscriptionId,
                ExternalCustomerId: null,
                IsActive: isActive
            )));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Kushki webhook processing failed");
            return Task.FromResult(Result<WebhookEventResult>.Failure("Webhook processing failed."));
        }
    }
}
