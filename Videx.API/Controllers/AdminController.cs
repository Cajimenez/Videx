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

    [HttpGet("businesses")]
    public async Task<IActionResult> GetAllBusinesses(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null,
        CancellationToken ct = default)
    {
        var result = await _businessService.GetAllAsync(page, pageSize, search, ct);
        return Ok(result.Value);
    }

    [HttpGet("stats")]
    public IActionResult GetStats()
    {
        // Placeholder — in production, aggregate from DB
        return Ok(new
        {
            totalBusinesses = 0,
            totalVideos = 0,
            totalUsers = 0,
            activeSubscriptions = 0,
            monthlyRevenue = 0.0m
        });
    }
}
