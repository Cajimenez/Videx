using Videx.Domain.Enums;

namespace Videx.Domain.Entities;

public class Subscription : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public Guid BusinessId { get; set; }
    public Business Business { get; set; } = null!;

    public string PlanName { get; set; } = "Monthly";
    public decimal Amount { get; set; } = 40.00m;
    public string Currency { get; set; } = "USD";
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;
    public DateTime StartDate { get; set; } = DateTime.UtcNow;
    public DateTime? EndDate { get; set; }
    public DateTime? NextBillingDate { get; set; }
    public string? PaymentMethod { get; set; }
    public string? ExternalSubscriptionId { get; set; }

    // Payments
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
