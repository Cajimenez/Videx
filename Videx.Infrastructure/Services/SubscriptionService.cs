using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Videx.Application.DTOs.Subscription;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Common;
using Videx.Domain.Entities;
using Videx.Domain.Enums;
using Videx.Domain.Interfaces;

namespace Videx.Infrastructure.Services;

public class SubscriptionService : ISubscriptionService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly IPaymentServiceFactory? _paymentFactory;
    private readonly UserManager<ApplicationUser>? _userManager;
    private readonly IConfiguration? _config;

    private string PlanName => _config?["Plan:Name"] ?? "Monthly";
    private decimal PlanAmount => decimal.TryParse(_config?["Plan:Amount"], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var a) ? a : 40.00m;
    private string PlanCurrency => _config?["Plan:Currency"] ?? "USD";
    private string PlanDescription => _config?["Plan:Description"] ?? "Videx Monthly Subscription";

    public SubscriptionService(
        IUnitOfWork uow,
        IMapper mapper,
        IPaymentServiceFactory? paymentFactory = null,
        UserManager<ApplicationUser>? userManager = null,
        IConfiguration? config = null)
    {
        _uow = uow;
        _mapper = mapper;
        _paymentFactory = paymentFactory;
        _userManager = userManager;
        _config = config;
    }

    public async Task<Result<SubscriptionDto>> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var sub = await _uow.Repository<Subscription>().Query()
            .Include(s => s.Business)
            .FirstOrDefaultAsync(s => s.Id == id, ct);
        if (sub == null) return Result<SubscriptionDto>.Failure("Subscription not found.");
        return Result<SubscriptionDto>.Success(_mapper.Map<SubscriptionDto>(sub));
    }

    public async Task<Result<SubscriptionDto>> GetActiveByBusinessIdAsync(Guid businessId, CancellationToken ct = default)
    {
        var sub = await _uow.Repository<Subscription>().Query()
            .Include(s => s.Business)
            .FirstOrDefaultAsync(s => s.BusinessId == businessId && s.Status == SubscriptionStatus.Active, ct);
        if (sub == null) return Result<SubscriptionDto>.Failure("No active subscription found.");
        return Result<SubscriptionDto>.Success(_mapper.Map<SubscriptionDto>(sub));
    }

    public async Task<Result<IReadOnlyList<SubscriptionDto>>> GetByUserIdAsync(string userId, CancellationToken ct = default)
    {
        var subs = await _uow.Repository<Subscription>().Query()
            .Include(s => s.Business)
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(ct);
        return Result<IReadOnlyList<SubscriptionDto>>.Success(_mapper.Map<List<SubscriptionDto>>(subs));
    }

    public async Task<Result<SubscriptionDto>> CreateAsync(CreateSubscriptionDto dto, string userId, CancellationToken ct = default)
    {
        var existing = await HasActiveSubscriptionAsync(dto.BusinessId, ct);
        if (existing) return Result<SubscriptionDto>.Failure("Business already has an active subscription.");

        var subscription = new Subscription
        {
            UserId = userId,
            BusinessId = dto.BusinessId,
            PlanName = PlanName,
            Amount = PlanAmount,
            Currency = PlanCurrency,
            Status = SubscriptionStatus.Active,
            StartDate = DateTime.UtcNow,
            NextBillingDate = DateTime.UtcNow.AddMonths(1),
            PaymentMethod = dto.PaymentMethod,
            ExternalSubscriptionId = null
        };

        await _uow.Repository<Subscription>().AddAsync(subscription, ct);
        await _uow.SaveChangesAsync(ct);
        return await GetByIdAsync(subscription.Id, ct);
    }

    public async Task<Result<InitiateSubscriptionResultDto>> InitiateAsync(CreateSubscriptionDto dto, string userId, CancellationToken ct = default)
    {
        var existing = await HasActiveSubscriptionAsync(dto.BusinessId, ct);
        if (existing) return Result<InitiateSubscriptionResultDto>.Failure("Business already has an active subscription.");

        if (_paymentFactory == null)
            return Result<InitiateSubscriptionResultDto>.Failure("Payment service not configured.");

        // Resolve customer email and name
        string customerEmail = dto.CustomerEmail ?? string.Empty;
        string customerName = "Videx Customer";
        if (_userManager != null)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user != null)
            {
                customerEmail = string.IsNullOrEmpty(customerEmail) ? (user.Email ?? string.Empty) : customerEmail;
                customerName = $"{user.FirstName} {user.LastName}".Trim();
                if (string.IsNullOrEmpty(customerName)) customerName = user.Email ?? "Videx Customer";
            }
        }

        // Create pending subscription record first (so we have an ID for PayPal return URL)
        var subscription = new Subscription
        {
            UserId = userId,
            BusinessId = dto.BusinessId,
            PlanName = PlanName,
            Amount = PlanAmount,
            Currency = PlanCurrency,
            Status = SubscriptionStatus.PastDue, // Pending until confirmed
            StartDate = DateTime.UtcNow,
            NextBillingDate = DateTime.UtcNow.AddMonths(1),
            PaymentMethod = dto.PaymentMethod,
            ExternalSubscriptionId = null
        };

        await _uow.Repository<Subscription>().AddAsync(subscription, ct);
        await _uow.SaveChangesAsync(ct);

        var paymentService = _paymentFactory.GetPaymentService(dto.PaymentMethod);

        var paymentRequest = new PaymentSubscriptionRequest(
            CustomerEmail: customerEmail,
            CustomerName: customerName,
            Amount: PlanAmount,
            Currency: PlanCurrency,
            Description: PlanDescription,
            PaymentMethodId: dto.PaymentToken
        );

        var paymentResult = await paymentService.CreateSubscriptionAsync(paymentRequest, ct);

        if (!paymentResult.IsSuccess)
        {
            // Clean up the pending subscription on failure
            subscription.Status = SubscriptionStatus.Cancelled;
            await _uow.Repository<Subscription>().UpdateAsync(subscription, ct);
            await _uow.SaveChangesAsync(ct);
            return Result<InitiateSubscriptionResultDto>.Failure(paymentResult.Error ?? "Payment initiation failed.");
        }

        // Store external subscription ID
        subscription.ExternalSubscriptionId = paymentResult.Value!.ExternalSubscriptionId;
        await _uow.Repository<Subscription>().UpdateAsync(subscription, ct);
        await _uow.SaveChangesAsync(ct);

        // Build approval URL with internal subscription ID appended for PayPal
        string? approvalUrl = paymentResult.Value.ApprovalUrl;
        if (dto.PaymentMethod.Equals("PayPal", StringComparison.OrdinalIgnoreCase) && approvalUrl != null)
        {
            var separator = approvalUrl.Contains('?') ? "&" : "?";
            approvalUrl = $"{approvalUrl}{separator}videx_sub_id={subscription.Id}";
        }

        // For synchronous providers (no redirect), activate the subscription immediately
        if (string.IsNullOrEmpty(approvalUrl))
        {
            subscription.Status = SubscriptionStatus.Active;
            subscription.StartDate = DateTime.UtcNow;
            subscription.NextBillingDate = DateTime.UtcNow.AddMonths(1);
            await _uow.Repository<Subscription>().UpdateAsync(subscription, ct);
            await _uow.SaveChangesAsync(ct);
        }

        return Result<InitiateSubscriptionResultDto>.Success(new InitiateSubscriptionResultDto(
            SubscriptionId: subscription.Id,
            Provider: paymentService.PaymentProvider,
            ApprovalUrl: approvalUrl,
            ClientSecret: null,
            PublishableKey: null
        ));
    }

    public async Task<Result> ConfirmPayPalAsync(string externalSubscriptionId, Guid subscriptionId, CancellationToken ct = default)
    {
        var sub = await _uow.Repository<Subscription>().GetByIdAsync(subscriptionId, ct);
        if (sub == null)
        {
            // Try finding by external ID as fallback
            sub = await _uow.Repository<Subscription>().Query()
                .FirstOrDefaultAsync(s => s.ExternalSubscriptionId == externalSubscriptionId, ct);
        }

        if (sub == null) return Result.Failure("Subscription not found.");

        sub.Status = SubscriptionStatus.Active;
        sub.ExternalSubscriptionId = externalSubscriptionId;
        sub.StartDate = DateTime.UtcNow;
        sub.NextBillingDate = DateTime.UtcNow.AddMonths(1);
        sub.UpdatedAt = DateTime.UtcNow;

        await _uow.Repository<Subscription>().UpdateAsync(sub, ct);
        await _uow.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> CancelAsync(Guid id, string userId, CancellationToken ct = default)
    {
        var sub = await _uow.Repository<Subscription>().GetByIdAsync(id, ct);
        if (sub == null) return Result.Failure("Subscription not found.");
        if (sub.UserId != userId) return Result.Failure("Unauthorized.");

        // Cancel with payment provider if we have an external ID
        if (!string.IsNullOrEmpty(sub.ExternalSubscriptionId) && _paymentFactory != null && !string.IsNullOrEmpty(sub.PaymentMethod))
        {
            try
            {
                var paymentService = _paymentFactory.GetPaymentService(sub.PaymentMethod);
                await paymentService.CancelSubscriptionAsync(sub.ExternalSubscriptionId, ct);
            }
            catch (Exception)
            {
                // Log but do not block cancellation if provider call fails
            }
        }

        sub.Status = SubscriptionStatus.Cancelled;
        sub.EndDate = DateTime.UtcNow;
        sub.UpdatedAt = DateTime.UtcNow;
        await _uow.Repository<Subscription>().UpdateAsync(sub, ct);
        await _uow.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> UpdateStatusByExternalIdAsync(string externalSubscriptionId, SubscriptionStatus status, CancellationToken ct = default)
    {
        var sub = await _uow.Repository<Subscription>().Query()
            .FirstOrDefaultAsync(s => s.ExternalSubscriptionId == externalSubscriptionId, ct);

        if (sub == null) return Result.Failure($"No subscription found with external ID: {externalSubscriptionId}");

        sub.Status = status;
        sub.UpdatedAt = DateTime.UtcNow;
        if (status == SubscriptionStatus.Cancelled)
            sub.EndDate = DateTime.UtcNow;

        await _uow.Repository<Subscription>().UpdateAsync(sub, ct);
        await _uow.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<bool> HasActiveSubscriptionAsync(Guid businessId, CancellationToken ct = default)
        => await _uow.Repository<Subscription>().Query()
            .AnyAsync(s => s.BusinessId == businessId && s.Status == SubscriptionStatus.Active, ct);
}
