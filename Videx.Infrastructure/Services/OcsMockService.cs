using Videx.Application.DTOs.Ocs;
using Videx.Application.Interfaces.Services;

namespace Videx.Infrastructure.Services;

/// <summary>
/// Synthetic fallback for the OC Solutions camera API.
/// Activated automatically by OcsController when the upstream returns 401 or is unreachable.
/// Segments are deterministic (same slug + same day → same schedule) so the UI behaves
/// consistently during demos or while camera credentials are being configured.
/// </summary>
public sealed class OcsMockService : IOcsMockService
{
    // A short, publicly hosted test clip used for every mock segment.
    private const string DemoVideoUrl =
        "https://commondatastorage.googleapis.com/gtv-videos-bucket/sample/ForBiggerEscapes.mp4";

    // Duration of each mock segment in seconds (10 minutes).
    private const int SegmentSeconds = 600;

    public IReadOnlyList<OcsSegmentDto> GetTimeline(
        string cameraSlug, DateTimeOffset from, DateTimeOffset to)
    {
        var segments = new List<OcsSegmentDto>();

        // Stable hash (not GetHashCode — randomized per-process in .NET Core).
        var seed = StableHash(cameraSlug) ^ from.DayOfYear ^ from.Year;
        var rng  = new Random(seed);

        // Walk the range in SegmentSeconds-sized buckets and include ~60 % of them.
        var cursor = from;
        while (cursor < to)
        {
            var end = cursor.AddSeconds(SegmentSeconds);
            if (end > to) end = to;

            if (rng.NextDouble() > 0.40)
            {
                var dur = (int)(end - cursor).TotalSeconds;
                segments.Add(new OcsSegmentDto(
                    Url:      DemoVideoUrl,
                    Start:    cursor.UtcDateTime.ToString("O"),
                    End:      end.UtcDateTime.ToString("O"),
                    Duration: dur));
            }

            cursor = end;
        }

        return segments;
    }

    // Polynomial hash stable across .NET runs (GetHashCode is randomized per-process).
    private static int StableHash(string s)
    {
        unchecked
        {
            int h = 17;
            foreach (char c in s) h = h * 31 + c;
            return Math.Abs(h);
        }
    }

    public OcsPlaybackDto GetPlayback(string cameraSlug, DateTimeOffset at)
    {
        var start = at.AddSeconds(-at.Second).AddMinutes(-(at.Minute % 10));
        var end   = start.AddSeconds(SegmentSeconds);
        return new OcsPlaybackDto(
            Url:    DemoVideoUrl,
            Offset: (int)(at - start).TotalSeconds,
            Start:  start.UtcDateTime.ToString("O"),
            End:    end.UtcDateTime.ToString("O"));
    }
}
