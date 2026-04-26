using Microsoft.AspNetCore.Identity;

namespace Videx.Domain.Entities;

public class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public bool IsDeleted { get; set; } = false;
    public bool IsActive { get; set; } = true;
    public string? ProfilePictureUrl { get; set; }

    /// <summary>Optional email used for notifications (falls back to Email if not set).</summary>
    public string? NotificationEmail { get; set; }

    // Navigation properties
    public Business? Business { get; set; }
    public ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
