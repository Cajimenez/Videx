namespace Videx.Application.DTOs.Video;

public record VideoFilterDto(
    Guid? BusinessId = null,
    Guid? StoreLocationId = null,
    Guid? ZoneId = null,
    string? City = null,
    DateTime? DateFrom = null,
    DateTime? DateTo = null,
    TimeSpan? TimeFrom = null,
    TimeSpan? TimeTo = null,
    string? SearchTerm = null,
    int PageNumber = 1,
    int PageSize = 12
);
