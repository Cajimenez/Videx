namespace Videx.Domain.Entities;

public class Zone : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    // FK
    public Guid StoreLocationId { get; set; }
    public StoreLocation StoreLocation { get; set; } = null!;

    // Navigation
    public ICollection<Video> Videos { get; set; } = new List<Video>();
}
