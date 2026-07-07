using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Enums;

namespace Videx.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize(Roles = UserRole.Admin)]
public class AdminController : ControllerBase
{
    private readonly IBusinessService _businessService;
    private readonly ISubscriptionService _subscriptionService;

    public AdminController(IBusinessService businessService, ISubscriptionService subscriptionService)
    {
        _businessService = businessService;
        _subscriptionService = subscriptionService;
    }

    /// <summary>
    /// Returns ALL businesses regardless of subscription/trial status — for admin diagnosis.
    /// </summary>
    [HttpGet("businesses")]
    public async Task<IActionResult> GetAllBusinesses(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null,
        CancellationToken ct = default)
    {
        var result = await _businessService.GetAllAdminAsync(page, pageSize, search, ct);
        return Ok(result.Value);
    }

    [HttpGet("stats")]
    public IActionResult GetStats()
    {
        return Ok(new
        {
            totalBusinesses = 0,
            totalVideos = 0,
            totalUsers = 0,
            activeSubscriptions = 0,
            monthlyRevenue = 0.0m
        });
    }

    /// <summary>
    /// Returns all subscriptions for a business (any status) — useful for diagnosing
    /// why a business isn't appearing in the public listing.
    /// </summary>
    [HttpGet("businesses/{businessId:guid}/subscriptions")]
    public async Task<IActionResult> GetBusinessSubscriptions(Guid businessId, CancellationToken ct)
    {
        var result = await _subscriptionService.GetByBusinessIdAsync(businessId, ct);
        return Ok(result.Value);
    }

    /// <summary>
    /// Re-activates a subscription and extends its NextBillingDate by the given number of months.
    /// Use this to fix subscriptions that were incorrectly expired by the background job.
    /// </summary>
    [HttpPost("subscriptions/{subscriptionId:guid}/activate")]
    public async Task<IActionResult> ActivateSubscription(
        Guid subscriptionId,
        [FromQuery] int months = 1,
        CancellationToken ct = default)
    {
        var result = await _subscriptionService.AdminActivateAsync(subscriptionId, months, ct);
        if (!result.IsSuccess) return NotFound(new { error = result.Error });
        return Ok(result.Value);
    }
}
