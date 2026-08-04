using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Videx.Mobile.Models;
using Videx.Mobile.Services;

namespace Videx.Mobile.ViewModels;

[QueryProperty(nameof(Business), "Business")]
public partial class BusinessDetailViewModel : BaseViewModel
{
    private readonly ZoneService _zones;

    [ObservableProperty] private Business? _business;
    [ObservableProperty] private bool _hasZones;

    public ObservableCollection<Zone> Zones { get; } = [];

    public BusinessDetailViewModel(ZoneService zones) => _zones = zones;

    partial void OnBusinessChanged(Business? value)
    {
        if (value is not null)
            LoadZonesCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    private async Task LoadZonesAsync()
    {
        if (Business is null) return;
        await RunAsync(async () =>
        {
            Zones.Clear();
            var list = await _zones.GetByBusinessAsync(Business.Id);
            if (list is not null)
                foreach (var z in list)
                    Zones.Add(z);
            HasZones = Zones.Count > 0;
        });
    }

    [RelayCommand]
    private async Task OpenCameraAsync(Zone zone)
    {
        if (!zone.HasCamera)
        {
            await Shell.Current.DisplayAlert("Sin cámara", "Esta zona no tiene cámara configurada.", "OK");
            return;
        }
        await Shell.Current.GoToAsync("Camera", new Dictionary<string, object>
        {
            ["Zone"] = zone
        });
    }
}
