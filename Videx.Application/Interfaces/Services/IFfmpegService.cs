namespace Videx.Application.Interfaces.Services;

/// <summary>
/// Wraps ffprobe and ffmpeg for codec detection and on-the-fly transcoding.
/// </summary>
public interface IFfmpegService
{
    /// <summary>
    /// Probes the video codec name (e.g. "h264", "hevc") from a URL.
    /// ffprobe fetches only what it needs via HTTP Range requests, so it works
    /// with both faststart and non-faststart MP4 files.
    /// Returns null when ffprobe is unavailable or the probe fails.
    /// </summary>
    Task<string?> ProbeCodecAsync(string url, CancellationToken ct = default);

    /// <summary>
    /// Transcodes the video at <paramref name="sourceUrl"/> to H.264 fragmented MP4
    /// and writes the result to <paramref name="outputStream"/>.
    /// ffmpeg fetches the source via HTTP so it can seek non-faststart files.
    /// </summary>
    Task TranscodeToH264Async(string sourceUrl, Stream outputStream, CancellationToken ct = default);
}
