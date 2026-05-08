using Videx.Domain.Enums;

namespace Videx.Application.DTOs.Video;

public record VideoDto(
    Guid Id,
    string Title,
    string? Description,
    string FileName,
    string StoragePath,
    string? ThumbnailPath,
    long FileSizeBytes,
    int DurationSeconds,
    DateTime RecordedAt,
    VideoStatus Status,
    long ViewCount,
    Guid BusinessId,
    string BusinessName,
    Guid? StoreLocationId,
    string? StoreLocationName,
    string? City,
    Guid? ZoneId,
    string? ZoneName,
    DateTime CreatedAt
);
