using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Videx.Application.DTOs.Location;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Common;
using Videx.Domain.Entities;
using Videx.Domain.Interfaces;

namespace Videx.Infrastructure.Services;

public class StoreLocationService : IStoreLocationService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;

    public StoreLocationService(IUnitOfWork uow, IMapper mapper)
    {
        _uow = uow;
        _mapper = mapper;
    }

    public async Task<Result<StoreLocationDto>> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var location = await _uow.Repository<StoreLocation>().Query()
            .Include(l => l.Business)
            .FirstOrDefaultAsync(l => l.Id == id, ct);
        if (location == null) return Result<StoreLocationDto>.Failure("Location not found.");
        return Result<StoreLocationDto>.Success(_mapper.Map<StoreLocationDto>(location));
    }

    public async Task<Result<IReadOnlyList<StoreLocationDto>>> GetByBusinessIdAsync(Guid businessId, CancellationToken ct = default)
    {
        var locations = await _uow.Repository<StoreLocation>().Query()
            .Include(l => l.Business)
            .Where(l => l.BusinessId == businessId && l.IsActive)
            .ToListAsync(ct);
        return Result<IReadOnlyList<StoreLocationDto>>.Success(_mapper.Map<List<StoreLocationDto>>(locations));
    }

    public async Task<Result<StoreLocationDto>> CreateAsync(Guid businessId, CreateStoreLocationDto dto, string ownerId, CancellationToken ct = default)
    {
        var business = await _uow.Repository<Business>().GetByIdAsync(businessId, ct);
        if (business == null) return Result<StoreLocationDto>.Failure("Business not found.");
        if (business.OwnerId != ownerId) return Result<StoreLocationDto>.Failure("Unauthorized.");

        var location = _mapper.Map<StoreLocation>(dto);
        location.BusinessId = businessId;
        await _uow.Repository<StoreLocation>().AddAsync(location, ct);
        await _uow.SaveChangesAsync(ct);

        return await GetByIdAsync(location.Id, ct);
    }

    public async Task<Result<StoreLocationDto>> UpdateAsync(Guid id, CreateStoreLocationDto dto, string ownerId, CancellationToken ct = default)
    {
        var location = await _uow.Repository<StoreLocation>().Query()
            .Include(l => l.Business)
            .FirstOrDefaultAsync(l => l.Id == id, ct);
        if (location == null) return Result<StoreLocationDto>.Failure("Location not found.");
        if (location.Business.OwnerId != ownerId) return Result<StoreLocationDto>.Failure("Unauthorized.");

        _mapper.Map(dto, location);
        location.UpdatedAt = DateTime.UtcNow;
        await _uow.Repository<StoreLocation>().UpdateAsync(location, ct);
        await _uow.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    public async Task<Result> DeleteAsync(Guid id, string ownerId, CancellationToken ct = default)
    {
        var location = await _uow.Repository<StoreLocation>().Query()
            .Include(l => l.Business)
            .FirstOrDefaultAsync(l => l.Id == id, ct);
        if (location == null) return Result.Failure("Location not found.");
        if (location.Business.OwnerId != ownerId) return Result.Failure("Unauthorized.");

        location.IsDeleted = true;
        location.UpdatedAt = DateTime.UtcNow;
        await _uow.Repository<StoreLocation>().UpdateAsync(location, ct);
        await _uow.SaveChangesAsync(ct);
        return Result.Success();
    }
}
