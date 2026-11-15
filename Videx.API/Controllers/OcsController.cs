using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Entities;
using Videx.Domain.Interfaces;

namespace Videx.API.Controllers;

/// <summary>
/// Proxies requests to the OC Solutions timeline/playback API.
/// The API key is kept server-side — never exposed to the browser.
/// Falls back to IOcsMockService when the upstream returns 401 or is unreachable.
/// </summary>
[ApiController]
[Route("api/v1/ocs")]
public class OcsController : ControllerBase
{
    private readonly IHttpClientFactory _http;
    private readonly IUnitOfWork        _uow;
    private readonly IOcsMockService    _mock;

    public OcsController(IHttpClientFactory http, IUnitOfWork uow, IOcsMockService mock)
    {
        _http = http;
        _uow  = uow;
        _mock = mock;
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

            // Fall back to mock when upstream is not authorised or the API key is missing.
            if (resp.StatusCode == HttpStatusCode.Unauthorized)
                return Ok(_mock.GetTimeline(slug,
                    DateTimeOffset.Parse(from, null, System.Globalization.DateTimeStyles.RoundtripKind),
                    DateTimeOffset.Parse(to,   null, System.Globalization.DateTimeStyles.RoundtripKind)));

            var body = await resp.Content.ReadAsStringAsync(ct);
            return new ContentResult { Content = body, ContentType = "application/json", StatusCode = (int)resp.StatusCode };
        }
        catch (HttpRequestException ex) when (ex.InnerException is System.Net.Sockets.SocketException
                                           || ex.StatusCode == null)
        {
            // Upstream unreachable — serve mock data so the UI stays functional.
            return Ok(_mock.GetTimeline(slug,
                DateTimeOffset.Parse(from, null, System.Globalization.DateTimeStyles.RoundtripKind),
                DateTimeOffset.Parse(to,   null, System.Globalization.DateTimeStyles.RoundtripKind)));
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

            if (resp.StatusCode == HttpStatusCode.Unauthorized)
                return Ok(_mock.GetPlayback(slug,
                    DateTimeOffset.Parse(at, null, System.Globalization.DateTimeStyles.RoundtripKind)));

            var body = await resp.Content.ReadAsStringAsync(ct);
            return new ContentResult { Content = body, ContentType = "application/json", StatusCode = (int)resp.StatusCode };
        }
        catch (HttpRequestException ex) when (ex.InnerException is System.Net.Sockets.SocketException
                                           || ex.StatusCode == null)
        {
            return Ok(_mock.GetPlayback(slug,
                DateTimeOffset.Parse(at, null, System.Globalization.DateTimeStyles.RoundtripKind)));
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
