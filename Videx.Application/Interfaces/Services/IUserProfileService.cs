using Microsoft.AspNetCore.Http;
using Videx.Application.DTOs.Auth;
using Videx.Domain.Common;

namespace Videx.Application.Interfaces.Services;

public interface IUserProfileService
{
    Task<Result<UserProfileDto>> GetByIdAsync(string userId, CancellationToken ct = default);
    Task<Result<UserProfileDto>> UpdateAsync(string userId, UpdateUserProfileDto dto, CancellationToken ct = default);
    Task<Result<UserProfileDto>> UploadProfilePictureAsync(string userId, IFormFile file, CancellationToken ct = default);
}
