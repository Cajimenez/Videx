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
    /// Proxies the video file from R2 to the browser.
    ///
    /// H.264 → streamed directly with byte-range support (seeking works).
    /// H.265 → downloaded to a local temp file, transcoded to fragmented H.264
    ///          by FFmpeg, and streamed progressively to the browser.
    ///
    /// Using a local temp file lets ffprobe/ffmpeg seek freely inside the MP4
    /// (required for non-faststart recordings where moov is at the end of file).
    /// Codec result is cached per video ID (1 hour) so probing only runs once.
    /// </summary>
    [HttpGet("{id:guid}/stream")]
    public async Task<IActionResult> Stream(Guid id, CancellationToken ct)
    {
        _logger.LogWarning("STREAM requested for video {VideoId}", id);

        var pathResult = await _videoService.GetStoragePathAsync(id, ct);
        if (!pathResult.IsSuccess)
        {
            _logger.LogWarning("Stream 404: video {VideoId} not found in database ({Error})", id, pathResult.Error);
            return NotFound(new { error = "Video not found.", videoId = id });
        }

        var storagePath = pathResult.Value!;
        if (string.IsNullOrWhiteSpace(storagePath))
        {
            _logger.LogWarning("Stream 404: video {VideoId} has empty StoragePath in database", id);
            return NotFound(new { error = "Video storage path is not configured.", videoId = id });
        }

        _logger.LogWarning("STREAM video {VideoId} → R2 key: {StoragePath}", id, storagePath);

        var rangeHeader = Request.Headers["Range"].FirstOrDefault();

        // Increment view count only on the initial (non-range) request
        if (string.IsNullOrEmpty(rangeHeader))
            await _videoService.IncrementViewCountAsync(id, ct);

        // Safari (including iOS Safari) supports H.265 natively but REQUIRES a
        // faststart/fragmented MP4 container for progressive playback.  Camera
        // recordings typically have moov at the end (non-faststart), so we must
        // remux them into a fragmented MP4 — using -c copy (no re-encode) which
        // is much faster than transcoding.
        // Chrome/Chromium include "Safari" in their UA, so we exclude them.
        var userAgent = Request.Headers.UserAgent.ToString();
        var isSafari  = userAgent.Contains("Safari",   StringComparison.OrdinalIgnoreCase)
                     && !userAgent.Contains("Chrome",  StringComparison.OrdinalIgnoreCase)
                     && !userAgent.Contains("Chromium", StringComparison.OrdinalIgnoreCase);

        _logger.LogWarning("STREAM video {VideoId} userAgent={UserAgent} isSafari={IsSafari}", id, userAgent, isSafari);

        // ── Safari path: download temp file + remux to fragmented MP4 (copy) ──
        if (isSafari)
        {
            var tmpPath = Path.Combine(Path.GetTempPath(), $"videx_{id:N}_{Guid.NewGuid():N}.mp4");
            try
            {
                _logger.LogWarning("STREAM Safari: downloading R2 key '{StoragePath}' for video {VideoId}", storagePath, id);
                var r2Stream = await _storage.GetFileStreamAsync(storagePath, null, ct);
                if (r2Stream == null)
                {
                    _logger.LogWarning("Stream 404: R2 key '{StoragePath}' not found for Safari video {VideoId}", storagePath, id);
                    return NotFound(new { error = "Video file not found in storage.", videoId = id, storagePath });
                }
                await using (var tmpFile = System.IO.File.Create(tmpPath))
                    await r2Stream.Stream.CopyToAsync(tmpFile, ct);

                _logger.LogWarning("STREAM Safari: remuxing to fragmented MP4 for video {VideoId} ({Bytes} bytes)", id, new System.IO.FileInfo(tmpPath).Length);
                Response.ContentType = "video/mp4";
                Response.Headers["Cache-Control"]    = "no-store";
                Response.Headers["X-Video-Remuxed"]  = "fragmented-copy";
                await _ffmpeg.RemuxLocalFileToFragmentedMp4Async(tmpPath, Response.Body, ct);
                return new EmptyResult();
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Safari remux failed for {VideoId} (path: {StoragePath})", id, storagePath);
                throw new InvalidOperationException($"Safari remux failed for {id}", ex);
            }
            finally
            {
                if (System.IO.File.Exists(tmpPath))
                    try { System.IO.File.Delete(tmpPath); } catch { /* ignore */ }
            }
        }

        // ── Non-Safari: codec detection + H.265 → H.264 transcode if needed ──
        var cacheKey   = $"codec:{id}";
        var codecKnown = _cache.TryGetValue<string?>(cacheKey, out var codec);

        // hevc / hev1 / hvc1 are all H.265 identifiers
        var isHevc = codec is not null &&
                     (codec.Contains("hevc") || codec.Contains("hvc") || codec.Contains("265"));

        _logger.LogWarning("STREAM video {VideoId} codec cache: known={Known}, codec={Codec}, isHevc={IsHevc}",
            id, codecKnown, codec ?? "null", isHevc);

        // If codec is unknown, OR already confirmed H.265 → use temp-file path
        if (!codecKnown || isHevc)
        {
            // Unique path per request — prevents race conditions when multiple
            // users play the same video simultaneously.
            var tmpPath = Path.Combine(Path.GetTempPath(), $"videx_{id:N}_{Guid.NewGuid():N}.mp4");
            try
            {
                // Download the full file from R2 to a local temp file.
                // ffprobe/ffmpeg can then seek freely (required for non-faststart
                // MP4 files where the moov box sits at the end of the file).
                _logger.LogWarning("STREAM downloading R2 key '{StoragePath}' for video {VideoId}", storagePath, id);
                var r2Stream = await _storage.GetFileStreamAsync(storagePath, null, ct);
                if (r2Stream == null)
                {
                    _logger.LogWarning("Stream 404: R2 key '{StoragePath}' not found for video {VideoId}", storagePath, id);
                    return NotFound(new { error = "Video file not found in storage.", videoId = id, storagePath });
                }
                await using (var tmpFile = System.IO.File.Create(tmpPath))
                    await r2Stream.Stream.CopyToAsync(tmpFile, ct);

                _logger.LogWarning("STREAM downloaded video {VideoId} to temp file ({Bytes} bytes)", id, new System.IO.FileInfo(tmpPath).Length);

                // Probe codec from local file if not yet cached
                if (!codecKnown)
                {
                    codec = await _ffmpeg.ProbeLocalFileCodecAsync(tmpPath, ct);
                    _cache.Set(cacheKey, codec, TimeSpan.FromHours(1));
                    isHevc = codec is not null &&
                             (codec.Contains("hevc") || codec.Contains("hvc") || codec.Contains("265"));
                    _logger.LogWarning("STREAM probed video {VideoId}: codec={Codec}, isHevc={IsHevc}", id, codec ?? "null", isHevc);
                }

                if (isHevc)
                {
                    // Transcode H.265 → fragmented H.264, stream progressively.
                    // The browser starts playing as soon as the first fragment
                    // arrives — no need to wait for the full transcode to finish.
                    _logger.LogWarning("STREAM transcoding H.265 → H.264 for video {VideoId}", id);
                    Response.ContentType = "video/mp4";
                    Response.Headers["Cache-Control"]      = "no-store";
                    Response.Headers["X-Video-Transcoded"] = "hevc-to-h264";
                    await _ffmpeg.TranscodeLocalFileToH264Async(tmpPath, Response.Body, ct);
                    return new EmptyResult();
                }

                // Codec is H.264 — delete temp file and fall through to direct stream
                _logger.LogWarning("STREAM video {VideoId} is H.264; serving directly from R2", id);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Video processing failed for {VideoId} (path: {StoragePath})", id, storagePath);
                throw new InvalidOperationException($"Video processing failed for {id}", ex);
            }
            finally
            {
                // Always clean up — guaranteed even on error or cancellation
                if (System.IO.File.Exists(tmpPath))
                    try { System.IO.File.Delete(tmpPath); } catch { /* ignore */ }
            }
        }

        // ── H.264 (or unknown after temp-file fallback): stream directly ─────
        var fileStream = await _storage.GetFileStreamAsync(storagePath, rangeHeader, ct);
        if (fileStream == null)
        {
            _logger.LogWarning("Stream 404: R2 key '{StoragePath}' not found on direct stream for video {VideoId}", storagePath, id);
            return NotFound(new { error = "Video file not found in storage.", videoId = id, storagePath });
        }

        Response.Headers["Accept-Ranges"]  = "bytes";
        Response.Headers["Cache-Control"]  = "public, max-age=3600";
        Response.Headers["Content-Length"] = fileStream.ContentLength.ToString();

        if (fileStream.IsPartial)
        {
            Response.StatusCode = 206;
            Response.Headers["Content-Range"] =
                $"bytes {fileStream.RangeStart}-{fileStream.RangeEnd}/{fileStream.TotalLength}";
        }

        // EnableRangeProcessing=false — the R2 stream is non-seekable so we let
        // R2 handle byte-range logic and simply forward the stream as-is.
        return new Microsoft.AspNetCore.Mvc.FileStreamResult(fileStream.Stream, fileStream.ContentType)
        {
            EnableRangeProcessing = false
        };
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
