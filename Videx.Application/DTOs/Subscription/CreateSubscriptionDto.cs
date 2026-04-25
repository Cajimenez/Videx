namespace Videx.Application.DTOs.Subscription;

public record CreateSubscriptionDto(
    Guid BusinessId,
    string PaymentMethod,   // "PayPal" or "CreditCard"
    string? PaymentToken,   // Stripe: PaymentMethod ID from frontend; PayPal: null (redirect flow)
    string? CustomerEmail = null
);
