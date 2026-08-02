using Videx.Application.DTOs.Subscription;
using Videx.Domain.Common;
using Videx.Domain.Enums;

namespace Videx.Application.Interfaces.Services;

public interface ISubscriptionService
{
    Task<Result<SubscriptionDto>> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Result<SubscriptionDto>> GetActiveByBusinessIdAsync(Guid businessId, CancellationToken ct = default);
    Task<Result<IReadOnlyList<SubscriptionDto>>> GetByUserIdAsync(string userId, CancellationToken ct = default);
    Task<Result<IReadOnlyList<SubscriptionDto>>> GetByBusinessIdAsync(Guid businessId, CancellationToken ct = default);
    Task<Result<SubscriptionDto>> CreateAsync(CreateSubscriptionDto dto, string userId, CancellationToken ct = default);
    Task<Result> CancelAsync(Guid id, string userId, CancellationToken ct = default);
    Task<bool> HasActiveSubscriptionAsync(Guid businessId, CancellationToken ct = default);
    Task<bool> IsInGracePeriodAsync(Guid businessId, int graceDays, CancellationToken ct = default);

    /// <summary>
    /// Initiates a new subscription with the payment provider.
    /// For PayPal: creates a pending subscription and returns the approval URL.
    /// For Stripe: creates a pending subscription and returns the client secret.
    /// </summary>
    Task<Result<InitiateSubscriptionResultDto>> InitiateAsync(CreateSubscriptionDto dto, string userId, CancellationToken ct = default);

    /// <summary>
    /// Confirms a PayPal subscription after the user approves on PayPal and is redirected back.
    /// </summary>
    Task<Result> ConfirmPayPalAsync(string externalSubscriptionId, Guid subscriptionId, CancellationToken ct = default);

    /// <summary>
    /// Confirms a 2Checkout subscription after the user pays and is redirected back.
    /// orderRef is the order reference returned by 2Checkout in the return URL.
    /// </summary>
    Task<Result> ConfirmTwoCheckoutAsync(string orderRef, Guid subscriptionId, CancellationToken ct = default);

    /// <summary>
    /// Confirms a Tilopay subscription after the user pays and is redirected back.
    /// Stores the card token for future recurring billing.
    /// </summary>
    Task<Result> ConfirmTilopayAsync(ConfirmTilopayDto dto, CancellationToken ct = default);

    /// <summary>
    /// Charges all active Tilopay subscriptions whose NextBillingDate has passed.
    /// Called by TilopayRecurringBillingJob. Returns the count of successfully renewed subscriptions.
    /// </summary>
    Task<int> ProcessTilopayRenewalsAsync(CancellationToken ct = default);


    /// <summary>
    /// Updates a subscription's status by its external provider ID (used by PayPal / 2Checkout webhooks).
    /// </summary>
    Task<Result> UpdateStatusByExternalIdAsync(string externalSubscriptionId, SubscriptionStatus status, CancellationToken ct = default);

    /// <summary>
    /// Updates a subscription's status by its internal ID (used by Tilopay IPN webhooks).
    /// </summary>
    Task<Result> UpdateStatusByIdAsync(Guid subscriptionId, SubscriptionStatus status, CancellationToken ct = default);

    /// <summary>
    /// Admin: re-activates a subscription and extends its NextBillingDate by the given number of months.
    /// </summary>
    Task<Result<SubscriptionDto>> AdminActivateAsync(Guid subscriptionId, int months, CancellationToken ct = default);

    /// <summary>
    /// Marks every Active subscription whose NextBillingDate has passed as Expired.
    /// Called by the background expiration job. Returns the number of subscriptions expired.
    /// </summary>
    Task<int> ExpireOverdueSubscriptionsAsync(CancellationToken ct = default);

    /// <summary>
    /// Sends expiration-warning emails to active subscriptions expiring in exactly
    /// <paramref name="daysBeforeExpiry"/> days. Returns the number of emails sent.
    /// </summary>
    Task<int> SendExpirationWarningsAsync(int daysBeforeExpiry, CancellationToken ct = default);
}
