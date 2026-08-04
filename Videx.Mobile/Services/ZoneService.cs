using Videx.Mobile.Models;

namespace Videx.Mobile.Services;

public class ZoneService
{
    private readonly ApiService _api;
    public ZoneService(ApiService api) => _api = api;

    public Task<List<Zone>?> GetByLocationAsync(Guid locationId, CancellationToken ct = default)
        => _api.GetAsync<List<Zone>>($"zone/location/{locationId}", ct);

    public Task<List<Zone>?> GetByBusinessAsync(Guid businessId, CancellationToken ct = default)
        => _api.GetAsync<List<Zone>>($"zone/business/{businessId}", ct);
}
