using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Videx.Mobile.Services;

namespace Videx.Mobile.ViewModels;

public partial class ProfileViewModel : BaseViewModel
{
    private readonly AuthService _auth;

    [ObservableProperty] private string _fullName = "";
    [ObservableProperty] private string _email = "";
    [ObservableProperty] private string _role = "";
    [ObservableProperty] private string? _avatarUrl;

    public ProfileViewModel(AuthService auth)
    {
        _auth = auth;
        Refresh();
    }

    public void Refresh()
    {
        var user = _auth.CurrentUser;
        if (user is null) return;
        FullName  = user.FullName;
        Email     = user.Email;
        Role      = user.Role;
        AvatarUrl = user.ProfilePictureUrl;
    }

    [RelayCommand]
    private async Task LogoutAsync()
    {
        bool confirm = await Shell.Current.DisplayAlert(
            "Cerrar sesión", "¿Desea cerrar sesión?", "Sí", "Cancelar");

        if (!confirm) return;

        _auth.Logout();
        await Shell.Current.GoToAsync("//login");
    }
}
