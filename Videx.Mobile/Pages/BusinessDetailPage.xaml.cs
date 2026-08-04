using Videx.Mobile.ViewModels;

namespace Videx.Mobile.Pages;

public partial class BusinessDetailPage : ContentPage
{
    public BusinessDetailPage(BusinessDetailViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
