using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Videx.Application.Interfaces.Services;

namespace Videx.Infrastructure.Services;

/// <summary>
/// FFmpeg/ffprobe wrapper for codec detection and H.265 → H.264 transcoding.
/// Requires ffmpeg and ffprobe to be present on the system PATH (installed via
/// the Docker image's apt-get install ffmpeg step).
/// </summary>
public class FfmpegService : IFfmpegService
{
    private readonly ILogger<FfmpegService> _logger;

    public FfmpegService(ILogger<FfmpegService> logger)
    {
        _logger = logger;
    }

    // ── Codec probe ────────────────────────────────────────────────────────────

    /// <summary>
    /// Runs: ffprobe -v quiet -select_streams v:0 -show_entries stream=codec_name -of csv=p=0 {url}
    /// ffprobe uses HTTP Range requests to locate moov even in non-faststart MP4 files.
    /// </summary>
    public async Task<string?> ProbeCodecAsync(string url, CancellationToken ct = default)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(30));

            var psi = new ProcessStartInfo
            {
                FileName               = "ffprobe",
                Arguments              = $"-v quiet -select_streams v:0 -show_entries stream=codec_name -of csv=p=0 \"{url}\"",
                UseShellExecute        = false,
                RedirectStandardOutput = true,
                RedirectStandardError  = true,
                CreateNoWindow         = true
            };

            using var proc = Process.Start(psi)
                ?? throw new InvalidOperationException("Could not start ffprobe process.");

            var stdout = await proc.StandardOutput.ReadToEndAsync(cts.Token);
            await proc.WaitForExitAsync(cts.Token);

            var codec = stdout.Trim().ToLowerInvariant();
            if (codec.Length > 0)
            {
                _logger.LogInformation("ffprobe detected codec '{Codec}' for video", codec);
                return codec;
            }

            _logger.LogWarning("ffprobe returned empty codec output (exit {Code})", proc.ExitCode);
            return null;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("ffprobe timed out probing codec");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "ffprobe failed — is it installed? Assuming H.264.");
            return null;
        }
    }

    // ── Transcoding ────────────────────────────────────────────────────────────

    /// <summary>
    /// Transcodes the video at <paramref name="sourceUrl"/> to H.264 fragmented MP4.
    ///
    /// Key flags:
    ///   -preset ultrafast / -tune zerolatency  — minimal transcoding latency
    ///   -movflags frag_keyframe+empty_moov+default_base_moof  — fragmented MP4
    ///     so the browser can start playing before the whole file is downloaded
    ///     (no moov-at-end problem in the output)
    /// </summary>
    public async Task TranscodeToH264Async(string sourceUrl, Stream outputStream, CancellationToken ct = default)
    {
        var args =
            $"-i \"{sourceUrl}\" " +
            "-c:v libx264 -preset ultrafast -tune zerolatency -crf 23 " +
            "-c:a aac -b:a 128k " +
            "-movflags frag_keyframe+empty_moov+default_base_moof " +
            "-f mp4 pipe:1";

        var psi = new ProcessStartInfo
        {
            FileName               = "ffmpeg",
            Arguments              = args,
            UseShellExecute        = false,
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            CreateNoWindow         = true
        };

        using var proc = Process.Start(psi)
            ?? throw new InvalidOperationException("Could not start ffmpeg process.");

        // Drain stderr in the background to prevent the process from blocking
        var stderrTask = DrainStderrAsync(proc, ct);

        try
        {
            await proc.StandardOutput.BaseStream.CopyToAsync(outputStream, ct);
        }
        finally
        {
            await proc.WaitForExitAsync(ct);
            await stderrTask;
        }

        if (proc.ExitCode != 0)
            _logger.LogWarning("ffmpeg exited with code {Code}", proc.ExitCode);
        else
            _logger.LogInformation("ffmpeg transcoding completed successfully");
    }

    private async Task DrainStderrAsync(Process proc, CancellationToken ct)
    {
        try
        {
            var stderr = await proc.StandardError.ReadToEndAsync(ct);
            if (!string.IsNullOrWhiteSpace(stderr))
                _logger.LogDebug("ffmpeg stderr: {Stderr}", stderr);
        }
        catch { /* ignore */ }
    }
}
