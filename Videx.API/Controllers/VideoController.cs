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

        // Safari/iOS natively supports H.265 — use remux-copy instead of transcode.
        // Chrome/Chromium include "Safari" in their UA, so we exclude them.
        var userAgent = Request.Headers.UserAgent.ToString();
        var isSafari  = userAgent.Contains("Safari",    StringComparison.OrdinalIgnoreCase)
                     && !userAgent.Contains("Chrome",   StringComparison.OrdinalIgnoreCase)
                     && !userAgent.Contains("Chromium", StringComparison.OrdinalIgnoreCase);

        _logger.LogWarning("STREAM video {VideoId} isSafari={IsSafari}", id, isSafari);

        // ── Codec detection (cached 1 h) ─────────────────────────────────────
        var codecCacheKey = $"codec:{id}";
        _cache.TryGetValue<string?>(codecCacheKey, out var codec);
        var isHevc = codec is not null &&
                     (codec.Contains("hevc") || codec.Contains("hvc") || codec.Contains("265"));

        // transcodeToH264 = true only for non-Safari clients playing H.265 source
        bool transcodeToH264 = isHevc && !isSafari;

        // ── Processed-video cache ─────────────────────────────────────────────
        // Key includes the transcode flag so Safari (H.265 copy) and Chrome
        // (H.264 transcode) each have their own cache entry for the same video.
        var processCacheKey = $"processed:{id}:tc={transcodeToH264}";
        if (_cache.TryGetValue<byte[]>(processCacheKey, out var cachedVideo) && cachedVideo!.Length > 0)
        {
            _logger.LogWarning("STREAM video {VideoId} cache hit ({Bytes} bytes, tc={TC})", id, cachedVideo.Length, transcodeToH264);
            return File(cachedVideo, "video/mp4", enableRangeProcessing: true);
        }

        // ── Download R2 file to local temp ────────────────────────────────────
        var tmpPath = Path.Combine(Path.GetTempPath(), $"videx_{id:N}_{Guid.NewGuid():N}.mp4");
        try
        {
            _logger.LogWarning("STREAM video {VideoId} downloading from R2", id);
            var r2Stream = await _storage.GetFileStreamAsync(storagePath, null, ct);
            if (r2Stream == null)
                return NotFound(new { error = "Video file not found in storage.", videoId = id, storagePath });

            await using (var tmpFile = System.IO.File.Create(tmpPath))
                await r2Stream.Stream.CopyToAsync(tmpFile, ct);

            _logger.LogWarning("STREAM video {VideoId} downloaded ({Bytes} bytes)", id, new System.IO.FileInfo(tmpPath).Length);

            // Probe codec from local file if not yet cached
            if (codec == null)
            {
                codec = await _ffmpeg.ProbeLocalFileCodecAsync(tmpPath, ct);
                _cache.Set(codecCacheKey, codec, TimeSpan.FromHours(1));
                isHevc = codec is not null &&
                         (codec.Contains("hevc") || codec.Contains("hvc") || codec.Contains("265"));
                transcodeToH264 = isHevc && !isSafari;
                _logger.LogWarning("STREAM video {VideoId} codec={Codec} isHevc={IsHevc} transcodeToH264={TC}",
                    id, codec ?? "null", isHevc, transcodeToH264);
            }

            // ── Process → byte array (enables Content-Length + range support) ─
            _logger.LogWarning("STREAM video {VideoId} processing (transcodeToH264={TC})", id, transcodeToH264);
            var videoBytes = await _ffmpeg.ProcessToBufferAsync(tmpPath, transcodeToH264, ct);

            if (videoBytes.Length == 0)
            {
                _logger.LogWarning("STREAM video {VideoId} produced 0 bytes — source may be corrupt", id);
                return StatusCode(500, new { error = "Video processing produced no output.", videoId = id });
            }

            // Cache processed bytes (30 min) using the final key now that codec is known
            var finalCacheKey = $"processed:{id}:tc={transcodeToH264}";
            _cache.Set(finalCacheKey, videoBytes, TimeSpan.FromMinutes(30));

            _logger.LogWarning("STREAM video {VideoId} serving {Bytes} bytes (tc={TC})", id, videoBytes.Length, transcodeToH264);

            // FileContentResult with EnableRangeProcessing=true handles Accept-Ranges,
            // Content-Length, Content-Range, and 206 Partial Content automatically.
            return File(videoBytes, "video/mp4", enableRangeProcessing: true);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Video processing failed for {VideoId}", id);
            throw new InvalidOperationException($"Video processing failed for {id}", ex);
        }
        finally
        {
            if (System.IO.File.Exists(tmpPath))
                try { System.IO.File.Delete(tmpPath); } catch { /* ignore */ }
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
