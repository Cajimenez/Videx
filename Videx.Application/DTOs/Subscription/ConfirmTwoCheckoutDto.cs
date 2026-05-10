namespace Videx.Application.DTOs.Subscription;

/// <summary>
/// Sent by the frontend after the user is redirected back from 2Checkout.
/// order_ref and key come directly from the 2Checkout return URL query params.
/// </summary>
public record ConfirmTwoCheckoutDto(
    string OrderRef,        // 2Checkout order reference (order_ref query param)
    Guid   SubscriptionId,  // Our internal subscription ID (videx_sub_id query param)
    string? Key = null      // 2Checkout return signature (key query param) — optional extra verification
);
