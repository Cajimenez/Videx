using CommunityToolkit.Maui;
using CommunityToolkit.Maui.MediaElement;
using Microsoft.Extensions.Logging;
using Videx.Mobile.Pages;
using Videx.Mobile.Services;
using Videx.Mobile.ViewModels;

namespace Videx.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .UseMauiCommunityToolkitMediaElement()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // HTTP
        builder.Services.AddHttpClient();
        builder.Services.AddSingleton<ApiService>();

        // Services
        builder.Services.AddSingleton<AuthService>();
        builder.Services.AddSingleton<BusinessService>();
        builder.Services.AddSingleton<ZoneService>();
        builder.Services.AddSingleton<OcsService>();

        // ViewModels
        builder.Services.AddSingleton<LoginViewModel>();
        builder.Services.AddSingleton<BusinessListViewModel>();
        builder.Services.AddTransient<BusinessDetailViewModel>();
        builder.Services.AddTransient<CameraViewModel>();
        builder.Services.AddSingleton<ProfileViewModel>();

        // Pages
        builder.Services.AddSingleton<LoginPage>();
        builder.Services.AddSingleton<BusinessListPage>();
        builder.Services.AddTransient<BusinessDetailPage>();
        builder.Services.AddTransient<CameraPage>();
        builder.Services.AddSingleton<ProfilePage>();

        // Shell
        builder.Services.AddSingleton<AppShell>();
        builder.Services.AddSingleton<App>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
