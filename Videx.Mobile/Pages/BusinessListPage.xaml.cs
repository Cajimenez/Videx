using Videx.Mobile.ViewModels;

namespace Videx.Mobile.Pages;

public partial class BusinessListPage : ContentPage
{
    private readonly BusinessListViewModel _vm;

    public BusinessListPage(BusinessListViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (!_vm.IsBusy && _vm.Businesses.Count == 0)
            _vm.LoadCommand.Execute(null);
    }
}
