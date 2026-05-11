using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Security.Claims;
using Videx.Application.DTOs.Video;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Enums;

namespace Videx.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class VideoController : ControllerBase
{
    private readonly IVideoService _videoService;
    private readonly IFileStorageService _storage;
    private readonly IFfmpegService _ffmpeg;
    private readonly IMemoryCache _cache;
    private readonly ILogger<VideoController> _logger;

    public VideoController(
        IVideoService videoService,
        IFileStorageService storage,
        IFfmpegService ffmpeg,
        IMemoryCache cache,
        ILogger<VideoController> logger)
    {
        _videoService = videoService;
        _storage      = storage;
        _ffmpeg       = ffmpeg;
        _cache        = cache;
        _logger       = logger;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> GetFiltered([FromQuery] VideoFilterDto filter, CancellationToken ct)
    {
        var result = await _videoService.GetFilteredAsync(filter, ct);
        return Ok(result.Value);
    }

    /// <summary>
    /// Returns videos grouped into continuous playback sessions.
    /// Consecutive videos from the same zone (start-to-end gap ≤ 3 s by default)
    /// are merged into a single session that the player will play seamlessly.
    /// Used by the public browse / search page.
    /// </summary>
    [HttpGet("sessions")]
    public async Task<IActionResult> GetSessions(
        [FromQuery] VideoFilterDto filter,
        [FromQuery] int gapTolerance = 3,
        CancellationToken ct = default)
    {
        var result = await _videoService.GetSessionsAsync(filter, gapTolerance, ct);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });
        return Ok(result.Value);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _videoService.GetByIdAsync(id, ct);
        if (!result.IsSuccess) return NotFound(new { error = result.Error });
        return Ok(result.Value);
    }

    [HttpGet("business/{businessId:guid}")]
    public async Task<IActionResult> GetByBusiness(Guid businessId, CancellationToken ct)
    {
        var result = await _videoService.GetByBusinessIdAsync(businessId, ct);
        return Ok(result.Value);
    }

    /// <summary>
    /// Returns the URL the browser should use to stream the video.
    /// Always points to the API proxy endpoint so CORS and auth are handled
    /// server-side — no public access or CORS config required on R2.
    /// </summary>
    [HttpGet("{id:guid}/stream-url")]
    public async Task<IActionResult> GetStreamUrl(Guid id, CancellationToken ct)
    {
        // Increment view count (same as before) without exposing storage URL
        var result = await _videoService.IncrementViewCountAsync(id, ct);
        if (!result.IsSuccess) return NotFound(new { error = result.Error });

        var proxyUrl = $"{Request.Scheme}://{Request.Host}/api/v1/video/{id}/stream";
        return Ok(new { url = proxyUrl });
    }

    /// <summary>
    /// Proxies the video file from R2, processing it with ffmpeg so every client
    /// (Chrome, Firefox, Safari, iOS) can play it.
    ///
    /// All videos are recorded as non-faststart H.265 MP4 (moov at end of file).
    /// This means:
    ///   • Chrome/Firefox cannot play H.265 at all → must transcode to H.264.
    ///   • Safari supports H.265 natively but requires moov at the front →
    ///     must remux (copy) into a fragmented MP4.
    ///
    /// The full ffmpeg output is buffered to a byte array so ASP.NET Core can set
    /// Content-Length and handle byte-range (206) requests automatically.  This is
    /// critical for Safari, which fires several parallel range-probe requests before
    /// committing to playback; without a proper range response it refuses to play.
    ///
    /// The processed bytes are cached per video + encoding variant so Safari's
    /// probes hit the cache instead of re-downloading and re-processing.
    /// </summary>
    [HttpGet("{id:guid}/stream")]
    public async Task<IActionResult> Stream(Guid id, CancellationToken ct)
    {
        _logger.LogWarning("STREAM requested for video {VideoId}", id);

        var pathResult = await _videoService.GetStoragePathAsync(id, ct);
        if (!pathResult.IsSuccess)
        {
            _logger.LogWarning("Stream 404: video {VideoId} not found ({Error})", id, pathResult.Error);
            return NotFound(new { error = "Video not found.", videoId = id });
        }
        var storagePath = pathResult.Value!;
        if (string.IsNullOrWhiteSpace(storagePath))
            return NotFound(new { error = "Video storage path is not configured.", videoId = id });

        _logger.LogWarning("STREAM video {VideoId} → R2 key: {StoragePath}", id, storagePath);

        // Increment view count only on the initial (non-range) request
        if (string.IsNullOrEmpty(Request.Headers["Range"].FirstOrDefault()))
            await _videoService.IncrementViewCountAsync(id, ct);

        _logger.LogWarning("STREAM video {VideoId} UA={UA}", id, Request.Headers.UserAgent.ToString());

        // ── Codec detection (cached 1 h) ─────────────────────────────────────
        var codecCacheKey = $"codec:{id}";
        _cache.TryGetValue<string?>(codecCacheKey, out var codec);
        var isHevc = codec is not null &&
                     (codec.Contains("hevc") || codec.Contains("hvc") || codec.Contains("265"));

        // Always transcode H.265 → H.264 regardless of browser/device.
        // H.264 is the only codec universally supported by Chrome, Firefox, Safari,
        // iOS, and Android.  Remuxing H.265 with -c copy produces output that iOS
        // Safari rejects (HEVC parameter-set format, profile, or colour metadata
        // incompatibilities vary by camera/encoder).  Files are small so the 1–3 s
        // transcode cost is acceptable; the result is cached for 30 min.
        bool transcodeToH264 = isHevc;

        // ── Processed-video cache (stores the path to the processed temp file) ─
        // Using PhysicalFileResult avoids loading the entire video into RAM:
        // ASP.NET Core reads from disk in chunks and handles 206 range responses.
        var processCacheKey = $"processed:{id}:tc={transcodeToH264}";
        if (_cache.TryGetValue<string>(processCacheKey, out var cachedPath) &&
            !string.IsNullOrEmpty(cachedPath) && System.IO.File.Exists(cachedPath))
        {
            _logger.LogWarning("STREAM video {VideoId} cache hit → {Path}", id, cachedPath);
            return new PhysicalFileResult(cachedPath, "video/mp4") { EnableRangeProcessing = true };
        }

        // ── Download R2 file to local temp ────────────────────────────────────
        var tmpInput  = Path.Combine(Path.GetTempPath(), $"videx_in_{id:N}_{Guid.NewGuid():N}.mp4");
        var tmpOutput = Path.Combine(Path.GetTempPath(), $"videx_out_{id:N}_{Guid.NewGuid():N}.mp4");
        try
        {
            _logger.LogWarning("STREAM video {VideoId} downloading from R2", id);
            var r2Stream = await _storage.GetFileStreamAsync(storagePath, null, ct);
            if (r2Stream == null)
                return NotFound(new { error = "Video file not found in storage.", videoId = id, storagePath });

            await using (var tmpFile = System.IO.File.Create(tmpInput))
                await r2Stream.Stream.CopyToAsync(tmpFile, ct);

            _logger.LogWarning("STREAM video {VideoId} downloaded ({Bytes} bytes)", id, new System.IO.FileInfo(tmpInput).Length);

            // Probe codec from local file if not yet cached
            if (codec == null)
            {
                codec = await _ffmpeg.ProbeLocalFileCodecAsync(tmpInput, ct);
                _cache.Set(codecCacheKey, codec, TimeSpan.FromHours(1));
                isHevc = codec is not null &&
                         (codec.Contains("hevc") || codec.Contains("hvc") || codec.Contains("265"));
                transcodeToH264 = isHevc;
                _logger.LogWarning("STREAM video {VideoId} codec={Codec} isHevc={IsHevc} transcodeToH264={TC}",
                    id, codec ?? "null", isHevc, transcodeToH264);
            }

            // ── Process → temp file (zero in-memory overhead) ────────────────
            // ffmpeg writes to tmpOutput directly; PhysicalFileResult streams it
            // to the client in chunks, so no large byte[] ever lives in RAM.
            // -movflags +faststart ensures the moov box is at the front of the
            // output file, which is required for proper seek/range support.
            _logger.LogWarning("STREAM video {VideoId} processing to file (transcodeToH264={TC})", id, transcodeToH264);
            await _ffmpeg.ProcessToFileAsync(tmpInput, transcodeToH264, tmpOutput, ct);

            if (!System.IO.File.Exists(tmpOutput) || new System.IO.FileInfo(tmpOutput).Length == 0)
            {
                _logger.LogWarning("STREAM video {VideoId} produced 0 bytes — source may be corrupt", id);
                return StatusCode(500, new { error = "Video processing produced no output.", videoId = id });
            }

            var outputBytes = new System.IO.FileInfo(tmpOutput).Length;
            _logger.LogWarning("STREAM video {VideoId} processed to {Path} ({Bytes} bytes, tc={TC})",
                id, tmpOutput, outputBytes, transcodeToH264);

            // Cache the output file path (30 min).  Register an eviction callback
            // so the temp file is deleted when the cache entry expires or is evicted.
            var finalCacheKey = $"processed:{id}:tc={transcodeToH264}";
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(30))
                .RegisterPostEvictionCallback((key, value, reason, state) =>
                {
                    if (value is string path && System.IO.File.Exists(path))
                        try { System.IO.File.Delete(path); } catch { /* ignore */ }
                });
            _cache.Set(finalCacheKey, tmpOutput, cacheOptions);

            // PhysicalFileResult with EnableRangeProcessing=true handles Accept-Ranges,
            // Content-Length, Content-Range, and 206 Partial Content automatically,
            // reading from disk in chunks — no OOM risk regardless of file size.
            return new PhysicalFileResult(tmpOutput, "video/mp4") { EnableRangeProcessing = true };
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Video processing failed for {VideoId}", id);
            throw new InvalidOperationException($"Video processing failed for {id}", ex);
        }
        finally
        {
            // Always clean up the input temp file; the output file is managed by the cache.
            if (System.IO.File.Exists(tmpInput))
                try { System.IO.File.Delete(tmpInput); } catch { /* ignore */ }
        }
    }

    [HttpPost("upload")]
    [Authorize(Roles = UserRole.BusinessOwner)]
    [RequestSizeLimit(500_000_000)] // 500 MB
    public async Task<IActionResult> Upload([FromForm] UploadVideoDto dto, IFormFile file, CancellationToken ct)
    {
        if (file == null || file.Length == 0) return BadRequest("No video file provided.");
        var result = await _videoService.UploadAsync(file, dto, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { errors = result.Errors });
        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = UserRole.BusinessOwner)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UploadVideoDto dto, CancellationToken ct)
    {
        var result = await _videoService.UpdateAsync(id, dto, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { errors = result.Errors });
        return Ok(result.Value);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = UserRole.BusinessOwner)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var result = await _videoService.DeleteAsync(id, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });
        return NoContent();
    }

    /// <summary>
    /// Deletes every video that belongs to the given business in one operation.
    /// The caller must be the business owner.
    /// Returns the count of videos deleted.
    /// </summary>
    [HttpDelete("business/{businessId:guid}/all")]
    [Authorize(Roles = UserRole.BusinessOwner)]
    public async Task<IActionResult> DeleteAllByBusiness(Guid businessId, CancellationToken ct)
    {
        var result = await _videoService.DeleteAllByBusinessAsync(businessId, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });
        return Ok(new { deleted = result.Value });
    }

    /// <summary>
    /// Registers a video that was already uploaded directly to R2 by the Hetzner watcher script.
    /// No file upload needed — just metadata + the R2 storage path.
    /// </summary>
    [HttpPost("register")]
    [Authorize(Roles = UserRole.BusinessOwner)]
    public async Task<IActionResult> RegisterFromStorage([FromBody] RegisterVideoDto dto, CancellationToken ct)
    {
        var result = await _videoService.RegisterFromStorageAsync(dto, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { errors = result.Errors });
        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }
}
