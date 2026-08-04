using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Videx.Mobile.Models;
using Videx.Mobile.Services;

namespace Videx.Mobile.ViewModels;

public partial class BusinessListViewModel : BaseViewModel
{
    private readonly BusinessService _businesses;
    private readonly AuthService _auth;

    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private bool _hasItems;

    public ObservableCollection<Business> Businesses { get; } = [];

    public BusinessListViewModel(BusinessService businesses, AuthService auth)
    {
        _businesses = businesses;
        _auth = auth;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            Businesses.Clear();
            PagedResult<Business>? result;

            if (_auth.CurrentUser?.Role == "BusinessOwner")
            {
                var myList = await _businesses.GetMyAsync();
                result = myList is null ? null : new PagedResult<Business> { Items = myList };
            }
            else
            {
                result = await _businesses.GetAllAsync(search: SearchText.Trim());
            }

            if (result?.Items is not null)
                foreach (var b in result.Items)
                    Businesses.Add(b);

            HasItems = Businesses.Count > 0;
        });
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        await LoadAsync();
    }

    [RelayCommand]
    private async Task OpenBusinessAsync(Business business)
    {
        await Shell.Current.GoToAsync("BusinessDetail", new Dictionary<string, object>
        {
            ["Business"] = business
        });
    }
}
