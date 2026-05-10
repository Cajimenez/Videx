namespace Videx.Application.DTOs.Subscription;

/// <summary>
/// Sent by the frontend after the user is redirected back from the Tilopay hosted checkout.
/// All fields come directly from Tilopay's return URL query parameters.
/// </summary>
public record ConfirmTilopayDto(
    Guid   SubscriptionId,   // Our internal subscription ID (videx_sub_id param we embedded in the return URL)
    string OrderNumber,      // Our order number echoed back by Tilopay (order param)
    string Tpt,              // Tilopay's own transaction/order ID (tpt param)
    string Code,             // Payment result code — "1" means approved (code param)
    string CardToken,        // Tokenized card for future recurring charges (crd param)
    string OrderHash,        // HMAC-SHA256 signature from Tilopay (OrderHash param)
    string? Auth        = null,  // Authorization code (auth param)
    string? Description = null   // Result description (description param)
);
