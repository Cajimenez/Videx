using Videx.Mobile.ViewModels;

namespace Videx.Mobile.Pages;

public partial class CameraPage : ContentPage
{
    public CameraPage(CameraViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
