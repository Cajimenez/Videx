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

    /// <summary>
    /// Remuxes a local file into a fragmented MP4 using stream copy (no re-encode),
    /// writing the result to <paramref name="outputStream"/> progressively.
    ///
    /// Much faster than transcoding — only the container is rewritten.
    /// Fixes non-faststart recordings (moov at end) so Safari/iOS can play them.
    /// </summary>
    Task RemuxLocalFileToFragmentedMp4Async(string filePath, Stream outputStream, CancellationToken ct = default);

    /// <summary>
    /// Processes a local file into a fragmented MP4 and returns the result as a byte array.
    ///
    /// When <paramref name="transcodeToH264"/> is true, re-encodes video to H.264 (required
    /// for browsers that don't support H.265 natively, e.g. Chrome/Firefox).
    /// When false, uses stream copy — fast, codec-agnostic, fixes moov-at-end containers.
    ///
    /// Buffering the full output enables proper Content-Length and byte-range responses,
    /// which Safari requires before it will begin video playback.
    /// </summary>
    Task<byte[]> ProcessToBufferAsync(string filePath, bool transcodeToH264, CancellationToken ct = default);

    /// <summary>
    /// Processes a local file into a faststart MP4 written to <paramref name="outputPath"/>.
    /// Zero memory overhead — ffmpeg writes directly to the output file.
    ///
    /// Uses <c>-movflags +faststart</c> (moov at front) so ASP.NET Core's
    /// <c>PhysicalFileResult</c> can serve byte-range (206) requests correctly.
    ///
    /// When <paramref name="transcodeToH264"/> is true, re-encodes to H.264 (Chrome/Firefox).
    /// When false, uses stream copy — fast, fixes moov-at-end containers.
    /// </summary>
    Task ProcessToFileAsync(string inputPath, bool transcodeToH264, string outputPath, CancellationToken ct = default);
}
