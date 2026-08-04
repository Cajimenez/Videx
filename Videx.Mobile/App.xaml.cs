using Videx.Mobile.Services;

namespace Videx.Mobile;

public partial class App : Application
{
    private readonly AuthService _auth;

    public App(AuthService auth)
    {
        InitializeComponent();
        _auth = auth;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new AppShell());
    }

    protected override async void OnStart()
    {
        base.OnStart();

        await _auth.RestoreSessionAsync();

        var route = _auth.IsLoggedIn ? "//main" : "//login";
        await Shell.Current.GoToAsync(route);
    }
}
