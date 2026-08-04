namespace Videx.Mobile.Models;

public class AuthResponse
{
    public string Token { get; set; } = "";
    public string RefreshToken { get; set; } = "";
    public string UserId { get; set; } = "";
    public string Email { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Role { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public string? ProfilePictureUrl { get; set; }

    public string FullName => $"{FirstName} {LastName}".Trim();
}
