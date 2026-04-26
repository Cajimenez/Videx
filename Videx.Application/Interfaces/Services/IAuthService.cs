using Videx.Application.DTOs.Auth;
using Videx.Domain.Common;

namespace Videx.Application.Interfaces.Services;

public interface IAuthService
{
    Task<Result<AuthResponseDto>> RegisterAsync(RegisterDto dto, CancellationToken ct = default);
    Task<Result<AuthResponseDto>> LoginAsync(LoginDto dto, CancellationToken ct = default);
    Task<Result<AuthResponseDto>> RefreshTokenAsync(string refreshToken, CancellationToken ct = default);
    Task<Result> LogoutAsync(string userId, CancellationToken ct = default);
    Task<Result> ForgotPasswordAsync(ForgotPasswordDto dto, CancellationToken ct = default);
}
