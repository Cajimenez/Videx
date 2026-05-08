using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Videx.Application.Interfaces.Services;

namespace Videx.Infrastructure.Services;

/// <summary>
/// FFmpeg/ffprobe wrapper for codec detection and H.265 → H.264 transcoding.
/// Requires ffmpeg and ffprobe to be present on the system PATH (installed via
/// apt-get install ffmpeg in the Dockerfile).
/// </summary>
public class FfmpegService : IFfmpegService
{
    private readonly ILogger<FfmpegService> _logger;

    public FfmpegService(ILogger<FfmpegService> logger)
    {
        _logger = logger;
    }

    // ── URL-based probe (fast path — no temp file needed) ─────────────────────

    /// <summary>
    /// Runs ffprobe against a remote URL. Works when the server supports HTTP Range
    /// requests (R2 presigned URLs do). May time-out or fail for non-seekable URLs.
    /// </summary>
    public async Task<string?> ProbeCodecAsync(string url, CancellationToken ct = default)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(20));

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
                ?? throw new InvalidOperationException("Could not start ffprobe.");

            var stdout = await proc.StandardOutput.ReadToEndAsync(cts.Token);
            await proc.WaitForExitAsync(cts.Token);

            var codec = stdout.Trim().ToLowerInvariant();
            if (codec.Length > 0)
            {
                _logger.LogInformation("ffprobe (URL) detected codec '{Codec}'", codec);
                return codec;
            }
            return null;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("ffprobe (URL) timed out");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "ffprobe (URL) failed");
            return null;
        }
    }

    // ── Local-file probe (reliable fallback) ──────────────────────────────────

    /// <summary>
    /// Runs ffprobe against a local file. ffprobe can seek freely so it handles
    /// non-faststart MP4 files (moov at end) without any issues.
    /// </summary>
    public async Task<string?> ProbeLocalFileCodecAsync(string filePath, CancellationToken ct = default)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(10));

            var psi = new ProcessStartInfo
            {
                FileName               = "ffprobe",
                Arguments              = $"-v quiet -select_streams v:0 -show_entries stream=codec_name -of csv=p=0 \"{filePath}\"",
                UseShellExecute        = false,
                RedirectStandardOutput = true,
                RedirectStandardError  = true,
                CreateNoWindow         = true
            };
            using var proc = Process.Start(psi)
                ?? throw new InvalidOperationException("Could not start ffprobe.");

            var stdout = await proc.StandardOutput.ReadToEndAsync(cts.Token);
            await proc.WaitForExitAsync(cts.Token);

            var codec = stdout.Trim().ToLowerInvariant();
            if (codec.Length > 0)
            {
                _logger.LogInformation("ffprobe (local) detected codec '{Codec}' for {File}", codec, Path.GetFileName(filePath));
                return codec;
            }

            _logger.LogWarning("ffprobe (local) returned empty output for {File}", Path.GetFileName(filePath));
            return null;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("ffprobe (local) timed out for {File}", Path.GetFileName(filePath));
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "ffprobe (local) failed for {File} — is ffmpeg installed?", Path.GetFileName(filePath));
            return null;
        }
    }

    // ── Local-file transcoding ─────────────────────────────────────────────────

    /// <summary>
    /// Transcodes a local file to H.264 fragmented MP4, writing output to
    /// <paramref name="outputStream"/> progressively.
    ///
    /// Using a local file as input means ffmpeg can seek to find the moov box
    /// even in non-faststart files — which is the common case for WSPORT's
    /// camera recordings.
    ///
    /// Key flags:
    ///   -preset ultrafast      — minimal CPU usage / latency
    ///   -tune zerolatency      — reduces buffering before first output
    ///   frag_keyframe+empty_moov+default_base_moof  — fragmented MP4 so the
    ///     browser starts playing as soon as the first fragment arrives
    /// </summary>
    public async Task TranscodeLocalFileToH264Async(string filePath, Stream outputStream, CancellationToken ct = default)
    {
        var args =
            $"-i \"{filePath}\" " +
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

        _logger.LogInformation("Starting ffmpeg transcode for {File}", Path.GetFileName(filePath));
        using var proc = Process.Start(psi)
            ?? throw new InvalidOperationException("Could not start ffmpeg.");

        // Drain stderr in background to prevent the process from blocking
        var stderrTask = DrainStderrAsync(proc, ct);

        try
        {
            await proc.StandardOutput.BaseStream.CopyToAsync(outputStream, ct);
        }
        finally
        {
            // Kill the process first so WaitForExitAsync has something to wait on.
            // This is a no-op if the process already exited normally.
            try { if (!proc.HasExited) proc.Kill(entireProcessTree: true); } catch { /* ignore */ }

            // Use a fresh token — ct may already be cancelled (client disconnected)
            using var exitCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            try { await proc.WaitForExitAsync(exitCts.Token); } catch { /* ignore */ }

            await stderrTask;
        }

        if (proc.ExitCode != 0)
            _logger.LogWarning("ffmpeg exited with code {Code} for {File}", proc.ExitCode, Path.GetFileName(filePath));
        else
            _logger.LogInformation("ffmpeg completed transcode for {File}", Path.GetFileName(filePath));
    }

    // ── Local-file remux (copy codecs, fix container) ─────────────────────────

    /// <summary>
    /// Remuxes a local file into a fragmented MP4 using stream copy (no re-encode).
    /// This is much faster than transcoding and sufficient for Safari/iOS which
    /// supports both H.264 and H.265 natively — but requires the moov box to be
    /// at the front of the file (faststart/fragmented layout) for progressive playback.
    ///
    /// Key flags:
    ///   -c:v copy / -c:a copy  — no re-encode, only repackage
    ///   frag_keyframe+empty_moov+default_base_moof  — fragmented MP4, moov at front
    /// </summary>
    public async Task RemuxLocalFileToFragmentedMp4Async(string filePath, Stream outputStream, CancellationToken ct = default)
    {
        var args =
            $"-i \"{filePath}\" " +
            "-c:v copy -c:a copy " +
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

        _logger.LogInformation("Starting ffmpeg remux (copy) for {File}", Path.GetFileName(filePath));
        using var proc = Process.Start(psi)
            ?? throw new InvalidOperationException("Could not start ffmpeg.");

        var stderrTask = DrainStderrAsync(proc, ct);

        try
        {
            await proc.StandardOutput.BaseStream.CopyToAsync(outputStream, ct);
        }
        finally
        {
            try { if (!proc.HasExited) proc.Kill(entireProcessTree: true); } catch { /* ignore */ }
            using var exitCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            try { await proc.WaitForExitAsync(exitCts.Token); } catch { /* ignore */ }
            await stderrTask;
        }

        if (proc.ExitCode != 0)
            _logger.LogWarning("ffmpeg remux exited with code {Code} for {File}", proc.ExitCode, Path.GetFileName(filePath));
        else
            _logger.LogInformation("ffmpeg remux completed for {File}", Path.GetFileName(filePath));
    }

    // ── Buffered processing (remux or transcode → byte array) ─────────────────

    /// <summary>
    /// Runs ffmpeg on a local file and returns the entire fragmented-MP4 output
    /// as a byte array.  The caller can then set Content-Length and let ASP.NET
    /// Core's FileContentResult handle byte-range (206) responses automatically.
    ///
    /// transcodeToH264 = true  → re-encode video to H.264 (for Chrome/Firefox
    ///                           which cannot play H.265 natively)
    /// transcodeToH264 = false → copy streams, only repackage the container
    ///                           (fast; fixes moov-at-end without re-encoding)
    /// </summary>
    public async Task<byte[]> ProcessToBufferAsync(string filePath, bool transcodeToH264, CancellationToken ct = default)
    {
        var videoArgs = transcodeToH264
            ? "-c:v libx264 -preset ultrafast -tune zerolatency -crf 23 -c:a aac -b:a 128k"
            : "-c:v copy -c:a copy";

        var args =
            $"-i \"{filePath}\" " +
            $"{videoArgs} " +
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

        _logger.LogInformation("ffmpeg ProcessToBuffer {File} (transcode={Transcode})", Path.GetFileName(filePath), transcodeToH264);
        using var proc = Process.Start(psi)
            ?? throw new InvalidOperationException("Could not start ffmpeg.");

        var stderrTask = DrainStderrAsync(proc, ct);
        using var buffer = new MemoryStream();

        try
        {
            await proc.StandardOutput.BaseStream.CopyToAsync(buffer, ct);
        }
        finally
        {
            try { if (!proc.HasExited) proc.Kill(entireProcessTree: true); } catch { /* ignore */ }
            using var exitCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            try { await proc.WaitForExitAsync(exitCts.Token); } catch { /* ignore */ }
            await stderrTask;
        }

        if (proc.ExitCode != 0)
            _logger.LogWarning("ffmpeg ProcessToBuffer exited with code {Code} for {File}", proc.ExitCode, Path.GetFileName(filePath));
        else
            _logger.LogInformation("ffmpeg ProcessToBuffer completed {File} → {Bytes} bytes", Path.GetFileName(filePath), buffer.Length);

        return buffer.ToArray();
    }

    // ── File-based processing (zero memory overhead) ──────────────────────────

    /// <summary>
    /// Runs ffmpeg on a local file and writes the processed MP4 to
    /// <paramref name="outputPath"/> on disk (no piping, no MemoryStream).
    /// Uses <c>-movflags +faststart</c> so the moov box is at the front of the
    /// output file, enabling full byte-range support via PhysicalFileResult.
    /// </summary>
    public async Task ProcessToFileAsync(string inputPath, bool transcodeToH264, string outputPath, CancellationToken ct = default)
    {
        var videoArgs = transcodeToH264
            ? "-c:v libx264 -preset ultrafast -tune zerolatency -crf 23 -c:a aac -b:a 128k"
            : "-c:v copy -c:a copy";

        // Write to a real file — use +faststart instead of fragmented/pipe flags.
        // +faststart rewrites the output after encoding to move moov to the front,
        // which is what PhysicalFileResult needs for random-access range requests.
        var args =
            $"-y -i \"{inputPath}\" " +
            $"{videoArgs} " +
            "-movflags +faststart " +
            $"-f mp4 \"{outputPath}\"";

        var psi = new ProcessStartInfo
        {
            FileName               = "ffmpeg",
            Arguments              = args,
            UseShellExecute        = false,
            RedirectStandardOutput = false, // not piping stdout
            RedirectStandardError  = true,
            CreateNoWindow         = true
        };

        _logger.LogInformation("ffmpeg ProcessToFile {Input} → {Output} (transcode={Transcode})",
            Path.GetFileName(inputPath), Path.GetFileName(outputPath), transcodeToH264);

        using var proc = Process.Start(psi)
            ?? throw new InvalidOperationException("Could not start ffmpeg.");

        var stderrTask = DrainStderrAsync(proc, ct);

        try
        {
            // ffmpeg writes to the output file; just wait for it to finish.
            // Use a fresh token if ct is already cancelled so we always wait a
            // short grace period for ffmpeg to flush and close the file.
            await proc.WaitForExitAsync(ct);
        }
        catch (OperationCanceledException)
        {
            try { if (!proc.HasExited) proc.Kill(entireProcessTree: true); } catch { /* ignore */ }
            using var exitCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            try { await proc.WaitForExitAsync(exitCts.Token); } catch { /* ignore */ }
            throw;
        }
        finally
        {
            await stderrTask;
        }

        if (proc.ExitCode != 0)
            _logger.LogWarning("ffmpeg ProcessToFile exited with code {Code} for {File}", proc.ExitCode, Path.GetFileName(inputPath));
        else
            _logger.LogInformation("ffmpeg ProcessToFile completed {Input} → {Output} ({Bytes} bytes)",
                Path.GetFileName(inputPath), Path.GetFileName(outputPath),
                File.Exists(outputPath) ? new FileInfo(outputPath).Length : 0);
    }

    private async Task DrainStderrAsync(Process proc, CancellationToken ct)
    {
        try
        {
            var stderr = await proc.StandardError.ReadToEndAsync(ct);
            if (!string.IsNullOrWhiteSpace(stderr))
                _logger.LogWarning("ffmpeg stderr: {Stderr}", stderr[..Math.Min(stderr.Length, 2000)]);
        }
        catch { /* ignore */ }
    }
}
