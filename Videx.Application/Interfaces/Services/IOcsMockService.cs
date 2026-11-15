using Videx.Application.DTOs.Ocs;

namespace Videx.Application.Interfaces.Services;

/// <summary>
/// Returns synthetic OCS data when the upstream camera API is unavailable.
/// Segments are deterministic: same cameraSlug + same day always yields the same schedule.
/// </summary>
public interface IOcsMockService
{
    IReadOnlyList<OcsSegmentDto> GetTimeline(string cameraSlug, DateTimeOffset from, DateTimeOffset to);
    OcsPlaybackDto               GetPlayback(string cameraSlug, DateTimeOffset at);
}
