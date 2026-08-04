using Videx.Mobile.Models;

namespace Videx.Mobile.Services;

public class BusinessService
{
    private readonly ApiService _api;
    public BusinessService(ApiService api) => _api = api;

    public Task<PagedResult<Business>?> GetAllAsync(int page = 1, int pageSize = 12, string? search = null, CancellationToken ct = default)
    {
        var url = $"business?page={page}&pageSize={pageSize}";
        if (!string.IsNullOrEmpty(search)) url += $"&search={Uri.EscapeDataString(search)}";
        return _api.GetAsync<PagedResult<Business>>(url, ct);
    }

    public Task<List<Business>?> GetMyAsync(CancellationToken ct = default)
        => _api.GetAsync<List<Business>>("business/my", ct);

    public Task<Business?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _api.GetAsync<Business>($"business/{id}", ct);
}
