using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Videx.Application.DTOs.Auth;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Common;
using Videx.Domain.Entities;

namespace Videx.Infrastructure.Services;

public class UserProfileService : IUserProfileService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IFileStorageService _storage;

    public UserProfileService(UserManager<ApplicationUser> userManager, IFileStorageService storage)
    {
        _userManager = userManager;
        _storage = storage;
    }

    public async Task<Result<UserProfileDto>> GetByIdAsync(string userId, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return Result<UserProfileDto>.Failure("User not found.");
        return Result<UserProfileDto>.Success(ToDto(user));
    }

    public async Task<Result<UserProfileDto>> UpdateAsync(string userId, UpdateUserProfileDto dto, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return Result<UserProfileDto>.Failure("User not found.");

        user.FirstName        = dto.FirstName.Trim();
        user.LastName         = dto.LastName.Trim();
        user.NotificationEmail = string.IsNullOrWhiteSpace(dto.NotificationEmail)
                                    ? null
                                    : dto.NotificationEmail.Trim();
        user.UpdatedAt = DateTime.UtcNow;

        if (!string.IsNullOrWhiteSpace(dto.NewPassword))
        {
            if (string.IsNullOrWhiteSpace(dto.CurrentPassword))
                return Result<UserProfileDto>.Failure("Current password is required to set a new password.");

            var passwordCheck = await _userManager.CheckPasswordAsync(user, dto.CurrentPassword);
            if (!passwordCheck)
                return Result<UserProfileDto>.Failure("Current password is incorrect.");

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var passwordResult = await _userManager.ResetPasswordAsync(user, token, dto.NewPassword);
            if (!passwordResult.Succeeded)
            {
                var errors = string.Join(", ", passwordResult.Errors.Select(e => e.Description));
                return Result<UserProfileDto>.Failure(errors);
            }
        }

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            var errors = string.Join(", ", updateResult.Errors.Select(e => e.Description));
            return Result<UserProfileDto>.Failure(errors);
        }

        return Result<UserProfileDto>.Success(ToDto(user));
    }

    public async Task<Result<UserProfileDto>> UploadProfilePictureAsync(string userId, IFormFile file, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return Result<UserProfileDto>.Failure("User not found.");

        var rawPath = await _storage.UploadImageAsync(file, "avatars", ct);
        user.ProfilePictureUrl = _storage.GetPublicUrl(rawPath);
        user.UpdatedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            return Result<UserProfileDto>.Failure(errors);
        }

        return Result<UserProfileDto>.Success(ToDto(user));
    }

    private static UserProfileDto ToDto(ApplicationUser user) => new(
        user.Id,
        user.Email ?? string.Empty,
        user.FirstName,
        user.LastName,
        user.Role,
        user.ProfilePictureUrl,
        user.NotificationEmail
    );
}
