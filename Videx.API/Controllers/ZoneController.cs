using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Videx.Application.DTOs.Zone;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Entities;
using Videx.Domain.Enums;

namespace Videx.API.Controllers;

[ApiController]
[Route("api/v1/locations/{locationId:guid}/zones")]
public class ZoneController : ControllerBase
{
    private readonly IZoneService _zoneService;
    private readonly IEmailService _email;
    private readonly UserManager<ApplicationUser> _users;

    public ZoneController(
        IZoneService zoneService,
        IEmailService email,
        UserManager<ApplicationUser> users)
    {
        _zoneService = zoneService;
        _email       = email;
        _users       = users;
    }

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

        var zone = result.Value!;
        var user = await _users.FindByIdAsync(UserId);
        if (user?.Email is not null)
            _ = _email.SendAsync(user.Email,
                $"Zona creada: {zone.Name}",
                $"""
                <h2>Zona creada exitosamente</h2>
                <p><strong>Nombre:</strong> {zone.Name}</p>
                <p><strong>Zone ID:</strong> <code>{zone.Id}</code></p>
                <p><strong>Location ID:</strong> <code>{zone.StoreLocationId}</code></p>
                <p><strong>Local:</strong> {zone.StoreLocationName}</p>
                {(zone.CameraSlug is not null ? $"<p><strong>Camera Slug:</strong> <code>{zone.CameraSlug}</code></p>" : "")}
                <p style="color:#888;font-size:12px;">Guarda estos IDs para configuración y soporte técnico.</p>
                """, ct);

        return CreatedAtAction(nameof(GetById), new { locationId, id = zone.Id }, zone);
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
