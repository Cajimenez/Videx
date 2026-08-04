using Videx.Mobile.Models;

namespace Videx.Mobile.Services;

public class AuthService
{
    private const string TokenKey = "auth_token";
    private const string UserKey  = "auth_user";

    private readonly ApiService _api;

    public AuthResponse? CurrentUser { get; private set; }
    public bool IsLoggedIn => CurrentUser is not null;

    public AuthService(ApiService api) => _api = api;

    public async Task<bool> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        try
        {
            var result = await _api.PostAsync<AuthResponse>("auth/login", new { email, password }, ct);
            if (result is null) return false;

            CurrentUser = result;
            _api.SetToken(result.Token);

            await SecureStorage.SetAsync(TokenKey, result.Token);
            await SecureStorage.SetAsync(UserKey, System.Text.Json.JsonSerializer.Serialize(result));
            return true;
        }
        catch { return false; }
    }

    public async Task RestoreSessionAsync()
    {
        try
        {
            var token = await SecureStorage.GetAsync(TokenKey);
            var userJson = await SecureStorage.GetAsync(UserKey);
            if (token is null || userJson is null) return;

            var user = System.Text.Json.JsonSerializer.Deserialize<AuthResponse>(userJson);
            if (user is null || user.ExpiresAt < DateTime.UtcNow) return;

            CurrentUser = user;
            _api.SetToken(token);
        }
        catch { }
    }

    public void Logout()
    {
        CurrentUser = null;
        _api.SetToken(null);
        SecureStorage.Remove(TokenKey);
        SecureStorage.Remove(UserKey);
    }
}
