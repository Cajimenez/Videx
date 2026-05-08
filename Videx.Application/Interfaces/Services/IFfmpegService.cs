namespace Videx.Application.Interfaces.Services;

/// <summary>
/// Wraps ffprobe and ffmpeg for codec detection and on-the-fly transcoding.
/// </summary>
public interface IFfmpegService
{
    /// <summary>
    /// Probes the video codec name (e.g. "h264", "hevc") from a remote URL.
    /// Uses HTTP Range requests — works when the storage provider supports them.
    /// Returns null when ffprobe is unavailable or the probe fails.
    /// </summary>
    Task<string?> ProbeCodecAsync(string url, CancellationToken ct = default);

    /// <summary>
    /// Probes the video codec from a local file path.
    /// More reliable than URL probing because ffprobe can seek freely in the file.
    /// Returns null when ffprobe is unavailable or the probe fails.
    /// </summary>
    Task<string?> ProbeLocalFileCodecAsync(string filePath, CancellationToken ct = default);

    /// <summary>
    /// Transcodes a local file to H.264 fragmented MP4, writing the result to
    /// <paramref name="outputStream"/> progressively (browser can start playing
    /// before transcoding completes).
    /// </summary>
    Task TranscodeLocalFileToH264Async(string filePath, Stream outputStream, CancellationToken ct = default);
}
