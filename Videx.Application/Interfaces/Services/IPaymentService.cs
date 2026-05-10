using Videx.Domain.Common;

namespace Videx.Application.Interfaces.Services;

public interface IPaymentService
{
    string PaymentProvider { get; }

    /// <summary>
    /// Creates a subscription with the payment provider.
    /// PayPal: returns ApprovalUrl for redirect.
    /// Stripe: returns ClientSecret for frontend confirmation.
    /// </summary>
    Task<Result<PaymentSubscriptionResult>> CreateSubscriptionAsync(
        PaymentSubscriptionRequest request, CancellationToken ct = default);

    /// <summary>
    /// Cancels an active subscription with the provider.
    /// </summary>
    Task<Result> CancelSubscriptionAsync(string externalSubscriptionId, CancellationToken ct = default);

    /// <summary>
    /// Verifies and processes an incoming webhook payload.
    /// Returns the event type and relevant IDs.
    /// </summary>
    Task<Result<WebhookEventResult>> ProcessWebhookAsync(
        string payload, string? signature, CancellationToken ct = default);

    /// <summary>
    /// Charges a stored card token for a recurring payment (tokenization-based providers only).
    /// Returns the provider's order/transaction ID on success.
    /// Default implementation returns Failure — only override for providers that support it.
    /// </summary>
    Task<Result<string>> ChargeStoredCardAsync(
        string cardToken, decimal amount, string currency, string orderNumber,
        CancellationToken ct = default)
        => Task.FromResult(Result<string>.Failure("Provider does not support stored-card charges."));
}

public record PaymentSubscriptionRequest(
    string CustomerEmail,
    string CustomerName,
    decimal Amount,
    string Currency,
    string Description,
    string? PaymentMethodId = null,          // Stripe: PM id from frontend
    Guid?   InternalSubscriptionId = null    // Used by redirect providers to embed in return URL
);

public record PaymentSubscriptionResult(
    string ExternalSubscriptionId,
    string? ApprovalUrl,        // PayPal
    string? ClientSecret,       // Stripe
    string? CustomerId          // Stripe customer ID (for future use)
);

public record WebhookEventResult(
    string EventType,
    string? ExternalSubscriptionId,
    string? ExternalCustomerId,
    bool IsActive
);
