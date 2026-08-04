using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Videx.Mobile.Services;

namespace Videx.Mobile.ViewModels;

public partial class LoginViewModel : BaseViewModel
{
    private readonly AuthService _auth;

    [ObservableProperty] private string _email = "";
    [ObservableProperty] private string _password = "";

    public LoginViewModel(AuthService auth) => _auth = auth;

    [RelayCommand]
    private async Task LoginAsync()
    {
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Por favor ingrese su correo y contraseña.";
            return;
        }

        await RunAsync(async () =>
        {
            var ok = await _auth.LoginAsync(Email, Password);
            if (!ok)
            {
                ErrorMessage = "Correo o contraseña incorrectos.";
                return;
            }
            await Shell.Current.GoToAsync("//main");
        });
    }
}
