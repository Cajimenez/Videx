namespace Videx.Application.DTOs.Video;

public record UploadVideoDto(
    string Title,
    string? Description,
    Guid BusinessId,
    Guid? StoreLocationId,
    DateTime RecordedAt
);
