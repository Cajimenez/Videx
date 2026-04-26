namespace Videx.Application.DTOs.Auth;

public record UpdateUserProfileDto(
    string FirstName,
    string LastName,
    string? CurrentPassword,
    string? NewPassword,
    string? NotificationEmail = null
);
