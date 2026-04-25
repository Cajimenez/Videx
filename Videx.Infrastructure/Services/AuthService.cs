using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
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

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        JwtTokenService jwtTokenService,
        IMemoryCache cache)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _jwtTokenService = jwtTokenService;
        _cache = cache;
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
            dto.Role, _jwtTokenService.GetAccessTokenExpiry()));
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
            role, _jwtTokenService.GetAccessTokenExpiry()));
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
}
