using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Videx.Domain.Entities;
using Videx.Domain.Interfaces;

namespace Videx.API.Controllers;

/// <summary>
/// Proxies requests to the OC Solutions timeline/playback API.
/// The API key is kept server-side — never exposed to the browser.
/// </summary>
[ApiController]
[Route("api/v1/ocs")]
public class OcsController : ControllerBase
{
    private readonly IHttpClientFactory _http;
    private readonly IUnitOfWork _uow;

    public OcsController(IHttpClientFactory http, IUnitOfWork uow)
    {
        _http = http;
        _uow  = uow;
    }

    // GET /api/v1/ocs/timeline?zoneId=...&from=2026-05-13T00:00:00Z&to=2026-05-13T23:59:59Z
    [HttpGet("timeline")]
    public async Task<IActionResult> Timeline(
        [FromQuery] Guid   zoneId,
        [FromQuery] string from,
        [FromQuery] string to,
        CancellationToken  ct)
    {
        var slug = await GetCameraSlug(zoneId, ct);
        if (slug == null) return NotFound(new { error = "Zone not found or has no camera configured." });

        var client = _http.CreateClient("OcSolutions");
        var url    = $"timeline?cam={Uri.EscapeDataString(slug)}&from={Uri.EscapeDataString(from)}&to={Uri.EscapeDataString(to)}";

        try
        {
            var resp = await client.GetAsync(url, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);

            // Forward the upstream status code so the frontend can distinguish
            // "no recordings" (200 + []) from auth/server errors (401, 500, etc.)
            return new ContentResult { Content = body, ContentType = "application/json", StatusCode = (int)resp.StatusCode };
        }
        catch (HttpRequestException ex) when (ex.InnerException is System.Net.Sockets.SocketException)
        {
            return StatusCode(503, new { error = "Camera API is temporarily unavailable. Please try again later." });
        }
    }

    // GET /api/v1/ocs/playback?zoneId=...&at=2026-05-13T00:40:10Z
    [HttpGet("playback")]
    public async Task<IActionResult> Playback(
        [FromQuery] Guid   zoneId,
        [FromQuery] string at,
        CancellationToken  ct)
    {
        var slug = await GetCameraSlug(zoneId, ct);
        if (slug == null) return NotFound(new { error = "Zone not found or has no camera configured." });

        var client = _http.CreateClient("OcSolutions");
        var url    = $"playback?cam={Uri.EscapeDataString(slug)}&at={Uri.EscapeDataString(at)}";

        try
        {
            var resp = await client.GetAsync(url, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);

            return new ContentResult { Content = body, ContentType = "application/json", StatusCode = (int)resp.StatusCode };
        }
        catch (HttpRequestException ex) when (ex.InnerException is System.Net.Sockets.SocketException)
        {
            return StatusCode(503, new { error = "Camera API is temporarily unavailable. Please try again later." });
        }
    }

    private async Task<string?> GetCameraSlug(Guid zoneId, CancellationToken ct)
    {
        var zone = await _uow.Repository<Zone>().Query()
            .Where(z => z.Id == zoneId && !z.IsDeleted)
            .Select(z => z.CameraSlug)
            .FirstOrDefaultAsync(ct);
        return string.IsNullOrWhiteSpace(zone) ? null : zone;
    }
}
