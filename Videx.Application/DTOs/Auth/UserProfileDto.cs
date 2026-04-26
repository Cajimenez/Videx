namespace Videx.Application.DTOs.Auth;

public record UserProfileDto(
    string UserId,
    string Email,
    string FirstName,
    string LastName,
    string Role,
    string? ProfilePictureUrl,
    string? NotificationEmail = null
);
