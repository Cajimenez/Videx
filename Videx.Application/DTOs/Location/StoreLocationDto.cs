namespace Videx.Application.DTOs.Location;

public record StoreLocationDto(
    Guid Id,
    string Name,
    string Address,
    string City,
    string State,
    string Country,
    string? PostalCode,
    double? Latitude,
    double? Longitude,
    bool IsActive,
    Guid BusinessId,
    string BusinessName,
    DateTime CreatedAt
);
