using Videx.Mobile.Pages;

namespace Videx.Mobile;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Push-navigation routes (not in tab bar)
        Routing.RegisterRoute("BusinessDetail", typeof(BusinessDetailPage));
        Routing.RegisterRoute("Camera", typeof(CameraPage));
    }
}
