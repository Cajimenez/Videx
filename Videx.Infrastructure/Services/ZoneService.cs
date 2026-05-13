using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Videx.Application.DTOs.Zone;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Common;
using Videx.Domain.Entities;
using Videx.Domain.Interfaces;

namespace Videx.Infrastructure.Services;

public class ZoneService : IZoneService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;

    public ZoneService(IUnitOfWork uow, IMapper mapper)
    {
        _uow = uow;
        _mapper = mapper;
    }

    public async Task<Result<ZoneDto>> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var zone = await _uow.Repository<Zone>().Query()
            .Include(z => z.StoreLocation)
            .FirstOrDefaultAsync(z => z.Id == id, ct);
        if (zone == null) return Result<ZoneDto>.Failure("Zone not found.");
        return Result<ZoneDto>.Success(_mapper.Map<ZoneDto>(zone));
    }

    public async Task<Result<IReadOnlyList<ZoneDto>>> GetByLocationIdAsync(Guid locationId, CancellationToken ct = default)
    {
        var zones = await _uow.Repository<Zone>().Query()
            .Include(z => z.StoreLocation)
            .Where(z => z.StoreLocationId == locationId && z.IsActive)
            .OrderBy(z => z.Name)
            .ToListAsync(ct);
        return Result<IReadOnlyList<ZoneDto>>.Success(_mapper.Map<List<ZoneDto>>(zones));
    }

    public async Task<Result<ZoneDto>> CreateAsync(Guid locationId, CreateZoneDto dto, string ownerId, CancellationToken ct = default)
    {
        var location = await _uow.Repository<StoreLocation>().Query()
            .Include(l => l.Business)
            .FirstOrDefaultAsync(l => l.Id == locationId, ct);
        if (location == null) return Result<ZoneDto>.Failure("Store location not found.");
        if (location.Business.OwnerId != ownerId) return Result<ZoneDto>.Failure("Unauthorized.");

        var zone = _mapper.Map<Zone>(dto);
        zone.StoreLocationId = locationId;
        await _uow.Repository<Zone>().AddAsync(zone, ct);
        await _uow.SaveChangesAsync(ct);

        return await GetByIdAsync(zone.Id, ct);
    }

    public async Task<Result<ZoneDto>> UpdateAsync(Guid id, CreateZoneDto dto, string ownerId, CancellationToken ct = default)
    {
        var zone = await _uow.Repository<Zone>().Query()
            .Include(z => z.StoreLocation).ThenInclude(l => l.Business)
            .FirstOrDefaultAsync(z => z.Id == id, ct);
        if (zone == null) return Result<ZoneDto>.Failure("Zone not found.");
        if (zone.StoreLocation.Business.OwnerId != ownerId) return Result<ZoneDto>.Failure("Unauthorized.");

        zone.Name        = dto.Name;
        zone.Description = dto.Description;
        zone.CameraSlug  = dto.CameraSlug;
        zone.UpdatedAt   = DateTime.UtcNow;
        await _uow.Repository<Zone>().UpdateAsync(zone, ct);
        await _uow.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    public async Task<Result> DeleteAsync(Guid id, string ownerId, CancellationToken ct = default)
    {
        var zone = await _uow.Repository<Zone>().Query()
            .Include(z => z.StoreLocation).ThenInclude(l => l.Business)
            .FirstOrDefaultAsync(z => z.Id == id, ct);
        if (zone == null) return Result.Failure("Zone not found.");
        if (zone.StoreLocation.Business.OwnerId != ownerId) return Result.Failure("Unauthorized.");

        zone.IsDeleted = true;
        zone.UpdatedAt = DateTime.UtcNow;
        await _uow.Repository<Zone>().UpdateAsync(zone, ct);
        await _uow.SaveChangesAsync(ct);
        return Result.Success();
    }
}
