using Videx.Application.DTOs.Location;
using Videx.Domain.Common;

namespace Videx.Application.Interfaces.Services;

public interface IStoreLocationService
{
    Task<Result<StoreLocationDto>> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Result<IReadOnlyList<StoreLocationDto>>> GetByBusinessIdAsync(Guid businessId, CancellationToken ct = default);
    Task<Result<StoreLocationDto>> CreateAsync(Guid businessId, CreateStoreLocationDto dto, string ownerId, CancellationToken ct = default);
    Task<Result<StoreLocationDto>> UpdateAsync(Guid id, CreateStoreLocationDto dto, string ownerId, CancellationToken ct = default);
    Task<Result> DeleteAsync(Guid id, string ownerId, CancellationToken ct = default);
}
