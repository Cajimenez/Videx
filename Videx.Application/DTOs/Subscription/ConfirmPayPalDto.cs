namespace Videx.Application.DTOs.Subscription;

public record ConfirmPayPalDto(string ExternalSubscriptionId, Guid SubscriptionId);
