using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Videx.Application.DTOs.Location;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Entities;
using Videx.Domain.Enums;

namespace Videx.API.Controllers;

[ApiController]
[Route("api/v1/businesses/{businessId:guid}/locations")]
public class StoreLocationController : ControllerBase
{
    private readonly IStoreLocationService _locationService;
    private readonly IEmailService _email;
    private readonly UserManager<ApplicationUser> _users;

    public StoreLocationController(
        IStoreLocationService locationService,
        IEmailService email,
        UserManager<ApplicationUser> users)
    {
        _locationService = locationService;
        _email           = email;
        _users           = users;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> GetAll(Guid businessId, CancellationToken ct)
    {
        var result = await _locationService.GetByBusinessIdAsync(businessId, ct);
        return Ok(result.Value);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid businessId, Guid id, CancellationToken ct)
    {
        var result = await _locationService.GetByIdAsync(id, ct);
        if (!result.IsSuccess) return NotFound(new { error = result.Error });
        return Ok(result.Value);
    }

    [HttpPost]
    [Authorize(Roles = UserRole.BusinessOwner)]
    public async Task<IActionResult> Create(Guid businessId, [FromBody] CreateStoreLocationDto dto, CancellationToken ct)
    {
        var result = await _locationService.CreateAsync(businessId, dto, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { errors = result.Errors });

        var loc  = result.Value!;
        var user = await _users.FindByIdAsync(UserId);
        if (user?.Email is not null)
            _ = _email.SendAsync(user.Email,
                $"Local creado: {loc.Name}",
                $"""
                <h2>Local creado exitosamente</h2>
                <p><strong>Nombre:</strong> {loc.Name}</p>
                <p><strong>Location ID:</strong> <code>{loc.Id}</code></p>
                <p><strong>Business ID:</strong> <code>{loc.BusinessId}</code></p>
                <p><strong>Negocio:</strong> {loc.BusinessName}</p>
                <p style="color:#888;font-size:12px;">Guarda estos IDs para configuración y soporte técnico.</p>
                """, ct);

        return CreatedAtAction(nameof(GetById), new { businessId, id = loc.Id }, loc);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = UserRole.BusinessOwner)]
    public async Task<IActionResult> Update(Guid businessId, Guid id, [FromBody] CreateStoreLocationDto dto, CancellationToken ct)
    {
        var result = await _locationService.UpdateAsync(id, dto, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { errors = result.Errors });
        return Ok(result.Value);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = UserRole.BusinessOwner)]
    public async Task<IActionResult> Delete(Guid businessId, Guid id, CancellationToken ct)
    {
        var result = await _locationService.DeleteAsync(id, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });
        return NoContent();
    }
}
