using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Videx.Application.DTOs.Location;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Enums;

namespace Videx.API.Controllers;

[ApiController]
[Route("api/v1/businesses/{businessId:guid}/locations")]
public class StoreLocationController : ControllerBase
{
    private readonly IStoreLocationService _locationService;
    public StoreLocationController(IStoreLocationService locationService) => _locationService = locationService;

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
        return CreatedAtAction(nameof(GetById), new { businessId, id = result.Value!.Id }, result.Value);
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
