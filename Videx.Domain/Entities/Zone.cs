namespace Videx.Domain.Entities;

public class Zone : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>Camera slug used by the OC Solutions timeline API (e.g. "cam1").</summary>
    public string? CameraSlug { get; set; }

    // FK
    public Guid StoreLocationId { get; set; }
    public StoreLocation StoreLocation { get; set; } = null!;

    // Navigation
    public ICollection<Video> Videos { get; set; } = new List<Video>();
}
