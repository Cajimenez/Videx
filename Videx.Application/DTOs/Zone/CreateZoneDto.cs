namespace Videx.Application.DTOs.Zone;

public record CreateZoneDto(
    string Name,
    string? Description,
    string? CameraSlug = null
);
