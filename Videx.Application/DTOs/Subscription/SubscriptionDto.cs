using Videx.Domain.Enums;

namespace Videx.Application.DTOs.Subscription;

public record SubscriptionDto(
    Guid Id,
    string UserId,
    Guid BusinessId,
    string BusinessName,
    string PlanName,
    decimal Amount,
    string Currency,
    SubscriptionStatus Status,
    DateTime StartDate,
    DateTime? EndDate,
    DateTime? NextBillingDate,
    string? PaymentMethod,
    DateTime CreatedAt
);
