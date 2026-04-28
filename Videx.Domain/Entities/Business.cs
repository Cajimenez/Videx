namespace Videx.Domain.Entities;

public class Business : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public string? Website { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsVerified { get; set; } = false;

    // Free trial
    public DateTime? TrialStartDate { get; set; }
    public DateTime? TrialEndsAt { get; set; }
    public bool IsTrialActive => TrialEndsAt.HasValue && TrialEndsAt.Value > DateTime.UtcNow;

    // Owner
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser Owner { get; set; } = null!;

    // Navigation
    public ICollection<StoreLocation> StoreLocations { get; set; } = new List<StoreLocation>();
    public ICollection<Video> Videos { get; set; } = new List<Video>();
    public ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();
}
