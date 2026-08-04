namespace Videx.Mobile.Models;

public class Zone
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public Guid StoreLocationId { get; set; }
    public string StoreLocationName { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public string? CameraSlug { get; set; }

    public bool HasCamera => !string.IsNullOrEmpty(CameraSlug);
}
