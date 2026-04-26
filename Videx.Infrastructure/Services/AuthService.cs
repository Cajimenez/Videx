using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Videx.Application.DTOs.Auth;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Common;
using Videx.Domain.Entities;

namespace Videx.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly JwtTokenService _jwtTokenService;
    private readonly IMemoryCache _cache;
    private readonly IEmailService _email;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        JwtTokenService jwtTokenService,
        IMemoryCache cache,
        IEmailService email,
        ILogger<AuthService> logger)
    {
        _userManager    = userManager;
        _signInManager  = signInManager;
        _jwtTokenService = jwtTokenService;
        _cache          = cache;
        _email          = email;
        _logger         = logger;
    }

    public async Task<Result<AuthResponseDto>> RegisterAsync(RegisterDto dto, CancellationToken ct = default)
    {
        if (dto.Password != dto.ConfirmPassword)
            return Result<AuthResponseDto>.Failure("Passwords do not match.");

        var validRoles = new[] { "Admin", "BusinessOwner", "Client" };
        if (!validRoles.Contains(dto.Role))
            return Result<AuthResponseDto>.Failure("Invalid role specified.");

        var existingUser = await _userManager.FindByEmailAsync(dto.Email);
        if (existingUser != null)
            return Result<AuthResponseDto>.Failure("Email already registered.");

        var user = new ApplicationUser
        {
            UserName = dto.Email,
            Email = dto.Email,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Role = dto.Role
        };

        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            return Result<AuthResponseDto>.Failure(result.Errors.Select(e => e.Description));

        await _userManager.AddToRoleAsync(user, dto.Role);

        var token = _jwtTokenService.GenerateAccessToken(user, dto.Role);
        var refreshToken = _jwtTokenService.GenerateRefreshToken();
        _cache.Set($"refresh_{user.Id}", refreshToken, TimeSpan.FromDays(7));

        return Result<AuthResponseDto>.Success(new AuthResponseDto(
            token, refreshToken, user.Id, user.Email!, user.FirstName, user.LastName,
            dto.Role, _jwtTokenService.GetAccessTokenExpiry(), user.ProfilePictureUrl));
    }

    public async Task<Result<AuthResponseDto>> LoginAsync(LoginDto dto, CancellationToken ct = default)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email);
        if (user == null || !user.IsActive)
            return Result<AuthResponseDto>.Failure("Invalid credentials.");

        var result = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, false);
        if (!result.Succeeded)
            return Result<AuthResponseDto>.Failure("Invalid credentials.");

        var roles = await _userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? user.Role;

        var token = _jwtTokenService.GenerateAccessToken(user, role);
        var refreshToken = _jwtTokenService.GenerateRefreshToken();
        _cache.Set($"refresh_{user.Id}", refreshToken, TimeSpan.FromDays(7));

        return Result<AuthResponseDto>.Success(new AuthResponseDto(
            token, refreshToken, user.Id, user.Email!, user.FirstName, user.LastName,
            role, _jwtTokenService.GetAccessTokenExpiry(), user.ProfilePictureUrl));
    }

    public async Task<Result<AuthResponseDto>> RefreshTokenAsync(string refreshToken, CancellationToken ct = default)
    {
        // Simple in-memory refresh — in production, store in DB
        return Result<AuthResponseDto>.Failure("Refresh not implemented in this version.");
    }

    public Task<Result> LogoutAsync(string userId, CancellationToken ct = default)
    {
        _cache.Remove($"refresh_{userId}");
        return Task.FromResult(Result.Success());
    }

    public async Task<Result> ForgotPasswordAsync(ForgotPasswordDto dto, CancellationToken ct = default)
    {
        // Always return success to avoid email enumeration attacks
        var user = await _userManager.FindByEmailAsync(dto.Email);
        if (user == null || !user.IsActive)
            return Result.Success();

        // Generate a temporary password that meets the policy
        var tempPassword = GenerateTemporaryPassword();

        // Reset the password (remove old → add new)
        var removeResult = await _userManager.RemovePasswordAsync(user);
        if (!removeResult.Succeeded)
        {
            _logger.LogError("ForgotPassword: could not remove password for user {UserId}", user.Id);
            return Result.Success(); // silent — don't leak info
        }

        var addResult = await _userManager.AddPasswordAsync(user, tempPassword);
        if (!addResult.Succeeded)
        {
            _logger.LogError("ForgotPassword: could not set temp password for user {UserId}", user.Id);
            return Result.Success();
        }

        // Send temporary password via email (best-effort)
        var name = $"{user.FirstName} {user.LastName}".Trim();
        if (string.IsNullOrEmpty(name)) name = user.Email ?? dto.Email;

        await _email.SendAsync(
            user.Email!,
            "Your Videx temporary password",
            BuildForgotPasswordEmail(name, tempPassword),
            ct);

        return Result.Success();
    }

    // ── helpers ─────────────────────────────────────────────────────────────

    private static string GenerateTemporaryPassword()
    {
        const string upper   = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower   = "abcdefghjkmnpqrstuvwxyz";
        const string digits  = "23456789";
        const string all     = upper + lower + digits;

        var rng = new Random();
        var chars = new char[10];

        // Guarantee at least one of each required character class
        chars[0] = upper [rng.Next(upper.Length)];
        chars[1] = upper [rng.Next(upper.Length)];
        chars[2] = lower [rng.Next(lower.Length)];
        chars[3] = lower [rng.Next(lower.Length)];
        chars[4] = digits[rng.Next(digits.Length)];
        chars[5] = digits[rng.Next(digits.Length)];

        for (int i = 6; i < chars.Length; i++)
            chars[i] = all[rng.Next(all.Length)];

        // Shuffle
        return new string(chars.OrderBy(_ => rng.Next()).ToArray());
    }

    private static string BuildForgotPasswordEmail(string name, string tempPassword) => $"""
        <!DOCTYPE html>
        <html>
        <body style="font-family:Arial,sans-serif;background:#f5f5f5;margin:0;padding:20px;">
          <div style="max-width:520px;margin:0 auto;background:#fff;border-radius:12px;overflow:hidden;box-shadow:0 2px 8px rgba(0,0,0,.08);">
            <div style="background:linear-gradient(135deg,#6c63ff,#4facfe);padding:28px 32px;">
              <h1 style="color:#fff;margin:0;font-size:22px;">🔑 Password Reset</h1>
            </div>
            <div style="padding:28px 32px;">
              <p style="color:#333;font-size:15px;">Hi <strong>{name}</strong>,</p>
              <p style="color:#555;font-size:14px;line-height:1.6;">
                We received a request to reset your Videx password. Here is your temporary password:
              </p>
              <div style="background:#f8f7ff;border:2px dashed #6c63ff;border-radius:8px;padding:16px 24px;margin:20px 0;text-align:center;">
                <span style="font-size:22px;font-weight:700;letter-spacing:3px;color:#6c63ff;font-family:monospace;">{tempPassword}</span>
              </div>
              <p style="color:#555;font-size:14px;line-height:1.6;">
                Please log in with this password and change it immediately from your profile settings.
              </p>
              <p style="color:#e74c3c;font-size:13px;">
                ⚠️ If you did not request a password reset, please ignore this email — your account remains secure.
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
