namespace Videx.Application.DTOs.Location;

public record CreateStoreLocationDto(
    string Name,
    string Address,
    string City,
    string State,
    string Country,
    string? PostalCode,
    double? Latitude,
    double? Longitude
);
