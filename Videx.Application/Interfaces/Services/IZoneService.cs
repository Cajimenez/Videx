using Videx.Application.DTOs.Zone;
using Videx.Domain.Common;

namespace Videx.Application.Interfaces.Services;

public interface IZoneService
{
    Task<Result<ZoneDto>> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Result<IReadOnlyList<ZoneDto>>> GetByLocationIdAsync(Guid locationId, CancellationToken ct = default);
    Task<Result<ZoneDto>> CreateAsync(Guid locationId, CreateZoneDto dto, string ownerId, CancellationToken ct = default);
    Task<Result<ZoneDto>> UpdateAsync(Guid id, CreateZoneDto dto, string ownerId, CancellationToken ct = default);
    Task<Result> DeleteAsync(Guid id, string ownerId, CancellationToken ct = default);
}
