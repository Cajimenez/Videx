namespace Videx.Domain.Entities;

public class StoreLocation : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string? PostalCode { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public bool IsActive { get; set; } = true;

    // FK
    public Guid BusinessId { get; set; }
    public Business Business { get; set; } = null!;

    // Navigation
    public ICollection<Video> Videos { get; set; } = new List<Video>();
    public ICollection<Zone> Zones { get; set; } = new List<Zone>();
}
