using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Videx.Application.DTOs.Comment;
using Videx.Application.Interfaces.Services;

namespace Videx.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class CommentController : ControllerBase
{
    private readonly ICommentService _commentService;
    public CommentController(ICommentService commentService) => _commentService = commentService;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("video/{videoId:guid}")]
    public async Task<IActionResult> GetByVideo(Guid videoId, CancellationToken ct)
    {
        var result = await _commentService.GetByVideoIdAsync(videoId, ct);
        var isAuthenticated = User.Identity?.IsAuthenticated == true;

        // Strip profile picture URLs for unauthenticated callers so guest
        // requests never expose personal avatar URLs.
        var comments = result.Value?.Select(c => isAuthenticated
            ? c
            : c with { UserProfilePictureUrl = null });

        return Ok(comments);
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Create([FromBody] CreateCommentDto dto, CancellationToken ct)
    {
        var result = await _commentService.CreateAsync(dto, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });
        return Ok(result.Value);
    }

    [HttpDelete("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var result = await _commentService.DeleteAsync(id, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });
        return NoContent();
    }
}
