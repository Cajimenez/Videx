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

    // Navigation properties
    public Business? Business { get; set; }
    public ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();
}
