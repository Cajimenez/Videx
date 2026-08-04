namespace Videx.Mobile.Models;

public class Business
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Category { get; set; } = "";
    public string? LogoUrl { get; set; }
    public string? Website { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public bool IsActive { get; set; }
    public bool IsVerified { get; set; }
    public string OwnerId { get; set; } = "";
    public int LocationCount { get; set; }
    public int VideoCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? TrialEndsAt { get; set; }
    public bool IsTrialActive { get; set; }

    public string StatusLabel => IsActive ? "Activo" : "Inactivo";
    public Color StatusColor => IsActive ? Colors.LimeGreen : Colors.OrangeRed;
}

public class PagedResult<T>
{
    public List<T> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}
