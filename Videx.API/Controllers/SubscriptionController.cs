using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

    public SubscriptionController(ISubscriptionService subscriptionService)
    {
        _subscriptionService = subscriptionService;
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
    /// Initiates a PayPal subscription. Returns an approvalUrl to redirect the user to.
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
    /// Called after the user completes payment on 2Checkout and is redirected back.
    /// The frontend extracts order_ref and videx_sub_id from the return URL and posts them here.
    /// </summary>
    [HttpPost("2checkout/confirm")]
    public async Task<IActionResult> ConfirmTwoCheckout([FromBody] ConfirmTwoCheckoutDto dto, CancellationToken ct)
    {
        var result = await _subscriptionService.ConfirmTwoCheckoutAsync(dto.OrderRef, dto.SubscriptionId, ct);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });
        return Ok(new { message = "Subscription activated" });
    }

    /// <summary>
    /// Called after the user completes payment on Tilopay and is redirected back.
    /// The frontend reads all Tilopay query params from the return URL and posts them here.
    /// The card token (crd) is stored for future monthly renewals.
    /// </summary>
    [HttpPost("tilopay/confirm")]
    public async Task<IActionResult> ConfirmTilopay([FromBody] ConfirmTilopayDto dto, CancellationToken ct)
    {
        var result = await _subscriptionService.ConfirmTilopayAsync(dto, ct);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });
        return Ok(new { message = "Subscription activated" });
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        var result = await _subscriptionService.CancelAsync(id, UserId, ct);
        if (!result.IsSuccess) return BadRequest(new { error = result.Error });
        return NoContent();
    }
}
