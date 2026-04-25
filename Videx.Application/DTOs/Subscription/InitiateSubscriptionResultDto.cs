namespace Videx.Application.DTOs.Subscription;

/// <summary>
/// Returned from POST /subscription/initiate — tells the frontend what to do next.
/// </summary>
public record InitiateSubscriptionResultDto(
    Guid SubscriptionId,        // internal Videx subscription ID
    string Provider,            // "PayPal" | "Stripe"
    string? ApprovalUrl,        // PayPal: redirect here
    string? ClientSecret,       // Stripe: use with confirmCardPayment
    string? PublishableKey      // Stripe: needed by frontend Stripe.js
);
