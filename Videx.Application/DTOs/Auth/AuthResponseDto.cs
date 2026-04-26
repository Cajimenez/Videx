namespace Videx.Application.DTOs.Auth;

public record AuthResponseDto(
    string Token,
    string RefreshToken,
    string UserId,
    string Email,
    string FirstName,
    string LastName,
    string Role,
    DateTime ExpiresAt,
    string? ProfilePictureUrl = null
);
