using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
    public VideoController(IVideoService videoService) => _videoService = videoService;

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

    [HttpGet("{id:guid}/stream-url")]
    public async Task<IActionResult> GetStreamUrl(Guid id, CancellationToken ct)
    {
        var result = await _videoService.GetVideoStreamUrlAsync(id, ct);
        if (!result.IsSuccess) return NotFound(new { error = result.Error });

        // Build absolute URL so the browser can fetch the file directly from the API host
        var relativePath = result.Value!;
        var absoluteUrl = relativePath.StartsWith("http", StringComparison.OrdinalIgnoreCase)
            ? relativePath
            : $"{Request.Scheme}://{Request.Host}{relativePath}";

        return Ok(new { url = absoluteUrl });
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
