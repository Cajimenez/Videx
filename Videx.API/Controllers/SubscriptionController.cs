using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System.Security.Claims;
using Videx.Application.DTOs.Subscription;
using Videx.Application.Interfaces.Services;

namespace Videx.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class SubscriptionController : ControllerBase
{
    private readonly ISubscriptionService _subscriptionService;
    private readonly IConfiguration _config;

    public SubscriptionController(ISubscriptionService subscriptionService, IConfiguration config)
    {
        _subscriptionService = subscriptionService;
        _config = config;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("my")]
    public async Task<IActionResult> GetMy(CancellationToken ct)
    {
        var result = await _subscriptionService.GetByUserIdAsync(UserId, ct);
        return Ok(result.Value);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _subscriptionService.GetByIdAsync(id, ct);
        if (!result.IsSuccess) return NotFound(new { error = result.Error });
        return Ok(result.Value);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSubscriptionDto dto, CancellationToken ct)
    {
        var result = await _subscriptionService.CreateAsync(dto, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { errors = result.Errors });
        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    /// <summary>
    /// Initiates a subscription with the real payment provider.
    /// For PayPal: returns an approvalUrl to redirect to.
    /// For Kushki (CreditCard): processes immediately, no redirect needed.
    /// </summary>
    [HttpPost("initiate")]
    public async Task<IActionResult> Initiate([FromBody] CreateSubscriptionDto dto, CancellationToken ct)
    {
        var result = await _subscriptionService.InitiateAsync(dto, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { errors = result.Errors });
        return Ok(result.Value);
    }

    /// <summary>
    /// Called after the user approves the PayPal subscription and is redirected back.
    /// </summary>
    [HttpPost("paypal/confirm")]
    public async Task<IActionResult> ConfirmPayPal([FromBody] ConfirmPayPalDto dto, CancellationToken ct)
    {
        var result = await _subscriptionService.ConfirmPayPalAsync(dto.ExternalSubscriptionId, dto.SubscriptionId, ct);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });
        return Ok(new { message = "Subscription activated" });
    }

    /// <summary>
    /// Returns the Kushki public merchant ID needed by Kushki.js on the frontend.
    /// </summary>
    [HttpGet("kushki-config")]
    public IActionResult KushkiConfig()
    {
        return Ok(new
        {
            publicKey = _config["Kushki:PublicKey"] ?? "",
            inTestEnvironment = bool.Parse(_config["Kushki:InTestEnvironment"] ?? "true")
        });
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        var result = await _subscriptionService.CancelAsync(id, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });
        return NoContent();
    }
}
