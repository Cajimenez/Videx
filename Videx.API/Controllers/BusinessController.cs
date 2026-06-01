using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Videx.Application.DTOs.Business;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Entities;
using Videx.Domain.Enums;

namespace Videx.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class BusinessController : ControllerBase
{
    private readonly IBusinessService _businessService;
    private readonly IFileStorageService _storage;
    private readonly IEmailService _email;
    private readonly UserManager<ApplicationUser> _users;

    public BusinessController(
        IBusinessService businessService,
        IFileStorageService storage,
        IEmailService email,
        UserManager<ApplicationUser> users)
    {
        _businessService = businessService;
        _storage = storage;
        _email   = email;
        _users   = users;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 12, [FromQuery] string? search = null, CancellationToken ct = default)
    {
        var result = await _businessService.GetAllAsync(page, pageSize, search, ct);
        return Ok(result.Value);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _businessService.GetByIdAsync(id, ct);
        if (!result.IsSuccess) return NotFound(new { error = result.Error });
        return Ok(result.Value);
    }

    [HttpGet("my")]
    [Authorize(Roles = UserRole.BusinessOwner)]
    public async Task<IActionResult> GetMy(CancellationToken ct)
    {
        var result = await _businessService.GetByOwnerIdAsync(UserId, ct);
        if (!result.IsSuccess) return NotFound(new { error = result.Error });
        return Ok(result.Value);
    }

    [HttpPost]
    [Authorize(Roles = UserRole.BusinessOwner)]
    public async Task<IActionResult> Create([FromBody] CreateBusinessDto dto, CancellationToken ct)
    {
        var result = await _businessService.CreateAsync(dto, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { errors = result.Errors });

        var biz  = result.Value!;
        var user = await _users.FindByIdAsync(UserId);
        if (user?.Email is not null)
            _ = _email.SendAsync(user.Email,
                $"Negocio creado: {biz.Name}",
                $"""
                <h2>Negocio creado exitosamente</h2>
                <p><strong>Nombre:</strong> {biz.Name}</p>
                <p><strong>Business ID:</strong> <code>{biz.Id}</code></p>
                <p><strong>Owner ID:</strong> <code>{UserId}</code></p>
                <p style="color:#888;font-size:12px;">Guarda estos IDs para configuración y soporte técnico.</p>
                """, ct);

        return CreatedAtAction(nameof(GetById), new { id = biz.Id }, biz);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = UserRole.BusinessOwner)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateBusinessDto dto, CancellationToken ct)
    {
        var result = await _businessService.UpdateAsync(id, dto, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { errors = result.Errors });
        return Ok(result.Value);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = UserRole.BusinessOwner)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var result = await _businessService.DeleteAsync(id, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });
        return NoContent();
    }

    [HttpPost("{id:guid}/logo")]
    [Authorize(Roles = UserRole.BusinessOwner)]
    public async Task<IActionResult> UploadLogo(Guid id, IFormFile file, CancellationToken ct)
    {
        if (file == null || file.Length == 0) return BadRequest("No file provided.");
        var rawPath = await _storage.UploadImageAsync(file, "logos", ct);
        var logoUrl = _storage.GetPublicUrl(rawPath);   // e.g. /uploads/logos/uuid.jpg
        var result = await _businessService.UpdateLogoAsync(id, logoUrl, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });
        return Ok(result.Value);
    }
}
