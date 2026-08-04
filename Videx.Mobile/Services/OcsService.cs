using System.Text.Json;
using Videx.Mobile.Models;

namespace Videx.Mobile.Services;

public class OcsService
{
    private readonly ApiService _api;
    public OcsService(ApiService api) => _api = api;

    public Task<List<TimelineSegment>?> GetTimelineAsync(Guid zoneId, DateTime from, DateTime to, CancellationToken ct = default)
    {
        var url = $"ocs/timeline?zoneId={zoneId}&from={Uri.EscapeDataString(from.ToString("o"))}&to={Uri.EscapeDataString(to.ToString("o"))}";
        return _api.GetAsync<List<TimelineSegment>>(url, ct);
    }

    public async Task<VideoSegment?> GetPlaybackAsync(Guid zoneId, DateTime at, CancellationToken ct = default)
    {
        var url = $"ocs/playback?zoneId={zoneId}&at={Uri.EscapeDataString(at.ToString("o"))}";
        try
        {
            return await _api.GetAsync<VideoSegment>(url, ct);
        }
        catch { return null; }
    }
}
