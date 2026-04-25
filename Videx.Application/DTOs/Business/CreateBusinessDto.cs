namespace Videx.Application.DTOs.Business;

public record CreateBusinessDto(
    string Name,
    string Description,
    string Category,
    string? Website,
    string? Phone,
    string? Email
);
