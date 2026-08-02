using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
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
    private readonly IEmailService? _email;
    private readonly ILogger<SubscriptionService>? _logger;

    private string PlanName => _config?["Plan:Name"] ?? "Monthly";
    private decimal PlanAmount => decimal.TryParse(_config?["Plan:Amount"], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var a) ? a : 40.00m;
    private string PlanCurrency => _config?["Plan:Currency"] ?? "USD";
    private string PlanDescription => _config?["Plan:Description"] ?? "Videx Monthly Subscription";

    public SubscriptionService(
        IUnitOfWork uow,
        IMapper mapper,
        IPaymentServiceFactory? paymentFactory = null,
        UserManager<ApplicationUser>? userManager = null,
        IConfiguration? config = null,
        IEmailService? email = null,
        ILogger<SubscriptionService>? logger = null)
    {
        _uow            = uow;
        _mapper         = mapper;
        _paymentFactory = paymentFactory;
        _userManager    = userManager;
        _config         = config;
        _email          = email;
        _logger         = logger;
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

    public async Task<Result<IReadOnlyList<SubscriptionDto>>> GetByBusinessIdAsync(Guid businessId, CancellationToken ct = default)
    {
        var subs = await _uow.Repository<Subscription>().Query()
            .Include(s => s.Business)
            .Where(s => s.BusinessId == businessId)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(ct);
        return Result<IReadOnlyList<SubscriptionDto>>.Success(_mapper.Map<List<SubscriptionDto>>(subs));
    }

    public async Task<Result<SubscriptionDto>> AdminActivateAsync(Guid subscriptionId, int months, CancellationToken ct = default)
    {
        var sub = await _uow.Repository<Subscription>().GetByIdAsync(subscriptionId, ct);
        if (sub == null) return Result<SubscriptionDto>.Failure("Subscription not found.");

        sub.Status          = SubscriptionStatus.Active;
        sub.EndDate         = null;
        sub.NextBillingDate = DateTime.UtcNow.AddMonths(months);
        sub.UpdatedAt       = DateTime.UtcNow;

        await _uow.Repository<Subscription>().UpdateAsync(sub, ct);
        await _uow.SaveChangesAsync(ct);

        return await GetByIdAsync(sub.Id, ct);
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

        await SendSubscriptionConfirmationAsync(subscription, userId, ct);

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
            PaymentMethodId: dto.PaymentToken,
            InternalSubscriptionId: subscription.Id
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

        await SendSubscriptionConfirmationAsync(sub, sub.UserId, ct);

        return Result.Success();
    }

    public async Task<Result> ConfirmTwoCheckoutAsync(string orderRef, Guid subscriptionId, CancellationToken ct = default)
    {
        var sub = await _uow.Repository<Subscription>().GetByIdAsync(subscriptionId, ct);
        if (sub == null)
        {
            sub = await _uow.Repository<Subscription>().Query()
                .FirstOrDefaultAsync(s => s.ExternalSubscriptionId == orderRef, ct);
        }
        if (sub == null) return Result.Failure("Subscription not found.");

        sub.Status               = SubscriptionStatus.Active;
        sub.ExternalSubscriptionId = orderRef;
        sub.StartDate            = DateTime.UtcNow;
        sub.NextBillingDate      = DateTime.UtcNow.AddMonths(1);
        sub.UpdatedAt            = DateTime.UtcNow;

        await _uow.Repository<Subscription>().UpdateAsync(sub, ct);
        await _uow.SaveChangesAsync(ct);
        await SendSubscriptionConfirmationAsync(sub, sub.UserId, ct);
        return Result.Success();
    }

    public async Task<Result> ConfirmTilopayAsync(ConfirmTilopayDto dto, CancellationToken ct = default)
    {
        var sub = await _uow.Repository<Subscription>().GetByIdAsync(dto.SubscriptionId, ct);
        if (sub == null) return Result.Failure("Subscription not found.");

        if (dto.Code != "1")
        {
            _logger?.LogWarning(
                "Tilopay payment not approved for subscription {SubId}: code={Code} description={Desc}",
                dto.SubscriptionId, dto.Code, dto.Description);
            return Result.Failure($"Payment was not approved (code {dto.Code}: {dto.Description}).");
        }

        // Store the card token as ExternalSubscriptionId — used by the recurring billing job
        sub.Status                 = SubscriptionStatus.Active;
        sub.ExternalSubscriptionId = dto.CardToken;
        sub.StartDate              = DateTime.UtcNow;
        sub.NextBillingDate        = DateTime.UtcNow.AddMonths(1);
        sub.UpdatedAt              = DateTime.UtcNow;

        await _uow.Repository<Subscription>().UpdateAsync(sub, ct);
        await _uow.SaveChangesAsync(ct);
        await SendSubscriptionConfirmationAsync(sub, sub.UserId, ct);

        _logger?.LogInformation(
            "Tilopay subscription {SubId} confirmed (tpt={Tpt})", dto.SubscriptionId, dto.Tpt);
        return Result.Success();
    }

    public async Task<int> ProcessTilopayRenewalsAsync(CancellationToken ct = default)
    {
        if (_paymentFactory == null) return 0;

        var now = DateTime.UtcNow;

        // Find active Tilopay subscriptions whose billing date has passed
        var due = await _uow.Repository<Subscription>().Query()
            .Where(s => s.PaymentMethod == "Tilopay"
                     && s.Status == SubscriptionStatus.Active
                     && s.NextBillingDate.HasValue
                     && s.NextBillingDate.Value <= now
                     && !string.IsNullOrEmpty(s.ExternalSubscriptionId)
                     && s.ExternalSubscriptionId != "PENDING")
            .ToListAsync(ct);

        if (due.Count == 0) return 0;

        IPaymentService tilopay;
        try { tilopay = _paymentFactory.GetPaymentService("Tilopay"); }
        catch { return 0; }

        var renewed = 0;
        foreach (var sub in due)
        {
            var orderNumber = $"{sub.Id}-R{now:yyyyMMddHHmmss}";
            var chargeResult = await tilopay.ChargeStoredCardAsync(
                sub.ExternalSubscriptionId!, sub.Amount, sub.Currency, orderNumber, ct);

            if (chargeResult.IsSuccess)
            {
                sub.NextBillingDate = sub.NextBillingDate!.Value.AddMonths(1);
                sub.UpdatedAt       = now;
                await _uow.Repository<Subscription>().UpdateAsync(sub, ct);
                renewed++;

                _logger?.LogInformation(
                    "Tilopay renewal succeeded for subscription {SubId}", sub.Id);
            }
            else
            {
                // Mark as expired so the user knows payment failed
                sub.Status    = SubscriptionStatus.Expired;
                sub.EndDate   = now;
                sub.UpdatedAt = now;
                await _uow.Repository<Subscription>().UpdateAsync(sub, ct);

                _logger?.LogWarning(
                    "Tilopay renewal failed for subscription {SubId}: {Error}",
                    sub.Id, chargeResult.Error);
            }
        }

        await _uow.SaveChangesAsync(ct);
        return renewed;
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

    public async Task<Result> UpdateStatusByIdAsync(Guid subscriptionId, SubscriptionStatus status, CancellationToken ct = default)
    {
        var sub = await _uow.Repository<Subscription>().GetByIdAsync(subscriptionId, ct);
        if (sub == null) return Result.Failure($"No subscription found with ID: {subscriptionId}");

        sub.Status    = status;
        sub.UpdatedAt = DateTime.UtcNow;
        if (status == SubscriptionStatus.Cancelled || status == SubscriptionStatus.Expired)
            sub.EndDate = DateTime.UtcNow;

        await _uow.Repository<Subscription>().UpdateAsync(sub, ct);
        await _uow.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<bool> HasActiveSubscriptionAsync(Guid businessId, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        return await _uow.Repository<Subscription>().Query()
            .AnyAsync(s => s.BusinessId == businessId
                        && s.Status == SubscriptionStatus.Active
                        && (!s.NextBillingDate.HasValue || s.NextBillingDate.Value > now), ct);
    }

    public async Task<bool> IsInGracePeriodAsync(Guid businessId, int graceDays, CancellationToken ct = default)
    {
        var cutoff = DateTime.UtcNow.AddDays(-graceDays);
        return await _uow.Repository<Subscription>().Query()
            .AnyAsync(s => s.BusinessId == businessId
                        && s.Status == SubscriptionStatus.Expired
                        && s.EndDate.HasValue
                        && s.EndDate.Value >= cutoff, ct);
    }

    // ── Email helpers ────────────────────────────────────────────────────────

    private async Task SendSubscriptionConfirmationAsync(Subscription sub, string userId, CancellationToken ct)
    {
        if (_email == null || _userManager == null) return;
        try
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null || string.IsNullOrEmpty(user.Email)) return;

            var name     = $"{user.FirstName} {user.LastName}".Trim();
            if (string.IsNullOrEmpty(name)) name = user.Email;

            var nextBilling   = sub.NextBillingDate?.ToString("MMMM dd, yyyy") ?? "N/A";
            var emailTarget   = user.NotificationEmail ?? user.Email;

            await _email.SendAsync(
                emailTarget,
                "Your Videx subscription is now active!",
                BuildSubscriptionConfirmationEmail(name, sub.PlanName, sub.Amount, sub.Currency, nextBilling),
                ct);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error sending subscription confirmation email for subscription {SubId}", sub.Id);
        }
    }

    private static string BuildSubscriptionConfirmationEmail(
        string userName, string planName, decimal amount, string currency, string nextBilling) => $"""
        <!DOCTYPE html>
        <html>
        <body style="font-family:Arial,sans-serif;background:#f5f5f5;margin:0;padding:20px;">
          <div style="max-width:560px;margin:0 auto;background:#fff;border-radius:12px;overflow:hidden;box-shadow:0 2px 8px rgba(0,0,0,.08);">
            <div style="background:linear-gradient(135deg,#6c63ff,#4facfe);padding:28px 32px;">
              <h1 style="color:#fff;margin:0;font-size:22px;">🎉 Subscription Activated</h1>
            </div>
            <div style="padding:28px 32px;">
              <p style="color:#333;font-size:15px;">Hi <strong>{userName}</strong>,</p>
              <p style="color:#555;font-size:14px;line-height:1.6;">
                Thank you for subscribing to Videx! Your <strong>{planName}</strong> plan is now active.
              </p>
              <table style="width:100%;border-collapse:collapse;margin:20px 0;">
                <tr>
                  <td style="padding:10px 0;color:#777;font-size:13px;border-bottom:1px solid #eee;">Plan</td>
                  <td style="padding:10px 0;color:#333;font-size:13px;font-weight:600;text-align:right;border-bottom:1px solid #eee;">{planName}</td>
                </tr>
                <tr>
                  <td style="padding:10px 0;color:#777;font-size:13px;border-bottom:1px solid #eee;">Amount</td>
                  <td style="padding:10px 0;color:#333;font-size:13px;font-weight:600;text-align:right;border-bottom:1px solid #eee;">{amount:F2} {currency}</td>
                </tr>
                <tr>
                  <td style="padding:10px 0;color:#777;font-size:13px;">Next billing date</td>
                  <td style="padding:10px 0;color:#333;font-size:13px;font-weight:600;text-align:right;">{nextBilling}</td>
                </tr>
              </table>
              <p style="color:#555;font-size:14px;">You can manage your subscription from your Videx dashboard at any time.</p>
            </div>
            <div style="background:#f5f5f5;padding:16px 32px;text-align:center;">
              <p style="color:#aaa;font-size:12px;margin:0;">&copy; {DateTime.UtcNow.Year} Videx. All rights reserved.</p>
            </div>
          </div>
        </body>
        </html>
        """;

    public async Task<int> ExpireOverdueSubscriptionsAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        var overdue = await _uow.Repository<Subscription>().Query()
            .Include(s => s.Business)
                .ThenInclude(b => b.Owner)
            .Where(s => s.Status == SubscriptionStatus.Active
                     && s.NextBillingDate.HasValue
                     && s.NextBillingDate.Value <= now)
            .ToListAsync(ct);

        if (overdue.Count == 0) return 0;

        foreach (var sub in overdue)
        {
            sub.Status    = SubscriptionStatus.Expired;
            sub.EndDate   = sub.NextBillingDate ?? now;
            sub.UpdatedAt = now;
            await _uow.Repository<Subscription>().UpdateAsync(sub, ct);
            await SendExpirationEmailAsync(sub, ct);
        }

        await _uow.SaveChangesAsync(ct);
        return overdue.Count;
    }

    public async Task<int> SendExpirationWarningsAsync(int daysBeforeExpiry, CancellationToken ct = default)
    {
        if (_email == null) return 0;

        var windowStart = DateTime.UtcNow.Date.AddDays(daysBeforeExpiry);
        var windowEnd   = windowStart.AddDays(1);

        var subs = await _uow.Repository<Subscription>().Query()
            .Include(s => s.Business)
                .ThenInclude(b => b.Owner)
            .Where(s => s.Status == SubscriptionStatus.Active
                     && s.NextBillingDate.HasValue
                     && s.NextBillingDate.Value >= windowStart
                     && s.NextBillingDate.Value <  windowEnd)
            .ToListAsync(ct);

        foreach (var sub in subs)
            await SendExpirationWarningEmailAsync(sub, daysBeforeExpiry, ct);

        return subs.Count;
    }

    // ── Expiration email helpers ─────────────────────────────────────────────

    private async Task SendExpirationEmailAsync(Subscription sub, CancellationToken ct)
    {
        if (_email == null) return;
        try
        {
            var (recipientEmail, recipientName) = GetRecipientInfo(sub);
            if (string.IsNullOrEmpty(recipientEmail)) return;

            var endDate = (sub.EndDate ?? DateTime.UtcNow).ToString("MMMM dd, yyyy");
            await _email.SendAsync(
                recipientEmail,
                $"Your Videx subscription for {sub.Business?.Name ?? "your business"} has expired",
                BuildExpirationEmail(recipientName, sub.Business?.Name ?? string.Empty, sub.PlanName, endDate),
                ct);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error sending expiration email for subscription {SubId}", sub.Id);
        }
    }

    private async Task SendExpirationWarningEmailAsync(Subscription sub, int daysLeft, CancellationToken ct)
    {
        if (_email == null) return;
        try
        {
            var (recipientEmail, recipientName) = GetRecipientInfo(sub);
            if (string.IsNullOrEmpty(recipientEmail)) return;

            var expiryDate = sub.NextBillingDate!.Value.ToString("MMMM dd, yyyy");
            await _email.SendAsync(
                recipientEmail,
                $"Your Videx subscription expires in {daysLeft} day{(daysLeft == 1 ? "" : "s")}",
                BuildExpirationWarningEmail(recipientName, sub.Business?.Name ?? string.Empty, sub.PlanName, expiryDate, daysLeft),
                ct);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error sending expiration warning email for subscription {SubId}", sub.Id);
        }
    }

    private static (string email, string name) GetRecipientInfo(Subscription sub)
    {
        var owner = sub.Business?.Owner;
        if (owner != null)
        {
            var email = owner.NotificationEmail ?? owner.Email ?? string.Empty;
            var name  = $"{owner.FirstName} {owner.LastName}".Trim();
            if (string.IsNullOrEmpty(name)) name = email;
            return (email, name);
        }
        // Fallback to business email
        var bizEmail = sub.Business?.Email ?? string.Empty;
        return (bizEmail, sub.Business?.Name ?? string.Empty);
    }

    private static string BuildExpirationWarningEmail(
        string userName, string businessName, string planName, string expiryDate, int daysLeft) => $"""
        <!DOCTYPE html>
        <html>
        <body style="font-family:Arial,sans-serif;background:#f5f5f5;margin:0;padding:20px;">
          <div style="max-width:560px;margin:0 auto;background:#fff;border-radius:12px;overflow:hidden;box-shadow:0 2px 8px rgba(0,0,0,.08);">
            <div style="background:linear-gradient(135deg,#F0A500,#e67e00);padding:28px 32px;">
              <h1 style="color:#fff;margin:0;font-size:22px;">⚠️ Subscription Expiring Soon</h1>
            </div>
            <div style="padding:28px 32px;">
              <p style="color:#333;font-size:15px;">Hi <strong>{userName}</strong>,</p>
              <p style="color:#555;font-size:14px;line-height:1.6;">
                Your <strong>{planName}</strong> subscription for <strong>{businessName}</strong> will expire in
                <strong style="color:#e67e00;">{daysLeft} day{(daysLeft == 1 ? "" : "s")}</strong> on <strong>{expiryDate}</strong>.
              </p>
              <p style="color:#555;font-size:14px;line-height:1.6;">
                To avoid service interruption, please renew your subscription before that date.
              </p>
              <div style="text-align:center;margin:28px 0;">
                <a href="https://videxcr.com/dashboard/subscription"
                   style="background:#F0A500;color:#0d0d1a;text-decoration:none;padding:13px 32px;border-radius:8px;font-weight:700;font-size:14px;display:inline-block;">
                  Renew My Subscription
                </a>
              </div>
              <table style="width:100%;border-collapse:collapse;margin:20px 0;">
                <tr>
                  <td style="padding:10px 0;color:#777;font-size:13px;border-bottom:1px solid #eee;">Business</td>
                  <td style="padding:10px 0;color:#333;font-size:13px;font-weight:600;text-align:right;border-bottom:1px solid #eee;">{businessName}</td>
                </tr>
                <tr>
                  <td style="padding:10px 0;color:#777;font-size:13px;border-bottom:1px solid #eee;">Plan</td>
                  <td style="padding:10px 0;color:#333;font-size:13px;font-weight:600;text-align:right;border-bottom:1px solid #eee;">{planName}</td>
                </tr>
                <tr>
                  <td style="padding:10px 0;color:#777;font-size:13px;">Expiration date</td>
                  <td style="padding:10px 0;color:#e67e00;font-size:13px;font-weight:700;text-align:right;">{expiryDate}</td>
                </tr>
              </table>
              <p style="color:#999;font-size:12px;line-height:1.5;">
                If you have already renewed or have any questions, please contact us at
                <a href="mailto:ventas@ocsolutionscr.com" style="color:#F0A500;">ventas@ocsolutionscr.com</a>.
              </p>
            </div>
            <div style="background:#f5f5f5;padding:16px 32px;text-align:center;">
              <p style="color:#aaa;font-size:12px;margin:0;">&copy; {DateTime.UtcNow.Year} Videx. All rights reserved.</p>
            </div>
          </div>
        </body>
        </html>
        """;

    private static string BuildExpirationEmail(
        string userName, string businessName, string planName, string endDate) => $"""
        <!DOCTYPE html>
        <html>
        <body style="font-family:Arial,sans-serif;background:#f5f5f5;margin:0;padding:20px;">
          <div style="max-width:560px;margin:0 auto;background:#fff;border-radius:12px;overflow:hidden;box-shadow:0 2px 8px rgba(0,0,0,.08);">
            <div style="background:linear-gradient(135deg,#cc2200,#991800);padding:28px 32px;">
              <h1 style="color:#fff;margin:0;font-size:22px;">🔔 Subscription Expired</h1>
            </div>
            <div style="padding:28px 32px;">
              <p style="color:#333;font-size:15px;">Hi <strong>{userName}</strong>,</p>
              <p style="color:#555;font-size:14px;line-height:1.6;">
                Your <strong>{planName}</strong> subscription for <strong>{businessName}</strong> expired on
                <strong style="color:#cc2200;">{endDate}</strong>.
              </p>
              <p style="color:#555;font-size:14px;line-height:1.6;">
                Your account has been placed on a 7-day grace period. During this time you can still access and upload videos.
                After the grace period, uploads will be paused until you renew.
              </p>
              <div style="text-align:center;margin:28px 0;">
                <a href="https://videxcr.com/dashboard/subscription"
                   style="background:#cc2200;color:#fff;text-decoration:none;padding:13px 32px;border-radius:8px;font-weight:700;font-size:14px;display:inline-block;">
                  Renew Now
                </a>
              </div>
              <table style="width:100%;border-collapse:collapse;margin:20px 0;">
                <tr>
                  <td style="padding:10px 0;color:#777;font-size:13px;border-bottom:1px solid #eee;">Business</td>
                  <td style="padding:10px 0;color:#333;font-size:13px;font-weight:600;text-align:right;border-bottom:1px solid #eee;">{businessName}</td>
                </tr>
                <tr>
                  <td style="padding:10px 0;color:#777;font-size:13px;border-bottom:1px solid #eee;">Plan</td>
                  <td style="padding:10px 0;color:#333;font-size:13px;font-weight:600;text-align:right;border-bottom:1px solid #eee;">{planName}</td>
                </tr>
                <tr>
                  <td style="padding:10px 0;color:#777;font-size:13px;">Expired on</td>
                  <td style="padding:10px 0;color:#cc2200;font-size:13px;font-weight:700;text-align:right;">{endDate}</td>
                </tr>
              </table>
              <p style="color:#999;font-size:12px;line-height:1.5;">
                Need help? Contact us at
                <a href="mailto:ventas@ocsolutionscr.com" style="color:#F0A500;">ventas@ocsolutionscr.com</a>.
              </p>
            </div>
            <div style="background:#f5f5f5;padding:16px 32px;text-align:center;">
              <p style="color:#aaa;font-size:12px;margin:0;">&copy; {DateTime.UtcNow.Year} Videx. All rights reserved.</p>
            </div>
          </div>
        </body>
        </html>
        """;
}
