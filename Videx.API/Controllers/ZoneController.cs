using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Videx.Application.DTOs.Zone;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Enums;

namespace Videx.API.Controllers;

[ApiController]
[Route("api/v1/locations/{locationId:guid}/zones")]
public class ZoneController : ControllerBase
{
    private readonly IZoneService _zoneService;
    public ZoneController(IZoneService zoneService) => _zoneService = zoneService;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> GetAll(Guid locationId, CancellationToken ct)
    {
        var result = await _zoneService.GetByLocationIdAsync(locationId, ct);
        return Ok(result.Value);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid locationId, Guid id, CancellationToken ct)
    {
        var result = await _zoneService.GetByIdAsync(id, ct);
        if (!result.IsSuccess) return NotFound(new { error = result.Error });
        return Ok(result.Value);
    }

    [HttpPost]
    [Authorize(Roles = UserRole.BusinessOwner)]
    public async Task<IActionResult> Create(Guid locationId, [FromBody] CreateZoneDto dto, CancellationToken ct)
    {
        var result = await _zoneService.CreateAsync(locationId, dto, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { errors = result.Errors });
        return CreatedAtAction(nameof(GetById), new { locationId, id = result.Value!.Id }, result.Value);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = UserRole.BusinessOwner)]
    public async Task<IActionResult> Update(Guid locationId, Guid id, [FromBody] CreateZoneDto dto, CancellationToken ct)
    {
        var result = await _zoneService.UpdateAsync(id, dto, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { errors = result.Errors });
        return Ok(result.Value);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = UserRole.BusinessOwner)]
    public async Task<IActionResult> Delete(Guid locationId, Guid id, CancellationToken ct)
    {
        var result = await _zoneService.DeleteAsync(id, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });
        return NoContent();
    }
}
