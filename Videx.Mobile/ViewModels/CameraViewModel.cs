using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Videx.Mobile.Models;
using Videx.Mobile.Services;

namespace Videx.Mobile.ViewModels;

[QueryProperty(nameof(Zone), "Zone")]
public partial class CameraViewModel : BaseViewModel
{
    private readonly OcsService _ocs;

    [ObservableProperty] private Zone? _zone;
    [ObservableProperty] private string? _hlsUrl;
    [ObservableProperty] private bool _isPlaying;
    [ObservableProperty] private DateTime _selectedDate = DateTime.Today;
    [ObservableProperty] private bool _hasSegments;

    public ObservableCollection<TimelineSegment> Segments { get; } = [];

    public CameraViewModel(OcsService ocs) => _ocs = ocs;

    partial void OnZoneChanged(Zone? value)
    {
        if (value is not null)
            LoadTimelineCommand.ExecuteAsync(null);
    }

    partial void OnSelectedDateChanged(DateTime value)
    {
        LoadTimelineCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    public async Task LoadTimelineAsync()
    {
        if (Zone is null) return;
        await RunAsync(async () =>
        {
            Segments.Clear();
            HlsUrl = null;
            IsPlaying = false;

            var from = SelectedDate.Date.ToUniversalTime();
            var to   = from.AddDays(1).AddSeconds(-1);

            var list = await _ocs.GetTimelineAsync(Zone.Id, from, to);
            if (list is not null)
                foreach (var s in list)
                    Segments.Add(s);

            HasSegments = Segments.Count > 0;
        });
    }

    [RelayCommand]
    private async Task PlaySegmentAsync(TimelineSegment segment)
    {
        if (Zone is null) return;
        await RunAsync(async () =>
        {
            var at = DateTime.Parse(segment.From, null, System.Globalization.DateTimeStyles.RoundtripKind);
            var playback = await _ocs.GetPlaybackAsync(Zone.Id, at);
            if (playback?.HlsUrl is not null)
            {
                HlsUrl = playback.HlsUrl;
                IsPlaying = true;
            }
            else
            {
                await Shell.Current.DisplayAlert("Error", "No se pudo cargar este segmento.", "OK");
            }
        });
    }

    [RelayCommand]
    private void PreviousDay()
    {
        SelectedDate = SelectedDate.AddDays(-1);
    }

    [RelayCommand]
    private void NextDay()
    {
        if (SelectedDate < DateTime.Today)
            SelectedDate = SelectedDate.AddDays(1);
    }
}
