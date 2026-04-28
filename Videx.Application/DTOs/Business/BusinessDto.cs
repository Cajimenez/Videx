namespace Videx.Application.DTOs.Business;

public record BusinessDto(
    Guid Id,
    string Name,
    string Description,
    string Category,
    string? LogoUrl,
    string? Website,
    string? Phone,
    string? Email,
    bool IsActive,
    bool IsVerified,
    string OwnerId,
    int LocationCount,
    int VideoCount,
    DateTime CreatedAt,
    DateTime? TrialStartDate,
    DateTime? TrialEndsAt,
    bool IsTrialActive
);
