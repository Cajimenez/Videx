namespace Videx.Application.DTOs.Video;

/// <summary>
/// Represents one or more consecutive videos from the same zone grouped into
/// a single continuous playback session.
/// When SegmentCount == 1 this is just a regular single video.
/// </summary>
public record VideoSessionDto(
    /// <summary>The ID of the first (earliest) video in the session.</summary>
    Guid Id,

    /// <summary>All video IDs in chronological order — used by the player to queue segments.</summary>
    IReadOnlyList<Guid> VideoIds,

    /// <summary>Human-readable title, e.g. "Cámara 1 · 11:00 – 11:50".</summary>
    string Title,

    Guid  BusinessId,
    string BusinessName,

    Guid? StoreLocationId,
    string? StoreLocationName,
    string? City,

    Guid? ZoneId,
    string? ZoneName,

    /// <summary>UTC start time of the first segment.</summary>
    DateTime StartTime,

    /// <summary>UTC end time of the last segment (StartTime + Duration).</summary>
    DateTime EndTime,

    /// <summary>Sum of DurationSeconds across all segments.</summary>
    int TotalDurationSeconds,

    /// <summary>Number of consecutive video segments in this session.</summary>
    int SegmentCount,

    long TotalViewCount
);
