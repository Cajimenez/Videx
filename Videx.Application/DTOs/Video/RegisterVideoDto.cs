namespace Videx.Application.DTOs.Video;

/// <summary>
/// Used by the Hetzner watcher script to register a video
/// that was already uploaded directly to R2 storage.
/// </summary>
public record RegisterVideoDto(
    Guid BusinessId,
    Guid? StoreLocationId,
    Guid? ZoneId,
    string StoragePath,
    string FileName,
    string Title,
    string? Description,
    DateTime RecordedAt,
    string ContentType,
    long FileSizeBytes,
    int DurationSeconds = 0
);
