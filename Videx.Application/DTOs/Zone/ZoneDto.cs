namespace Videx.Application.DTOs.Zone;

public record ZoneDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    Guid StoreLocationId,
    string StoreLocationName,
    DateTime CreatedAt,
    string? CameraSlug = null
);
