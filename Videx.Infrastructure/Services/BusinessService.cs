using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Videx.Application.DTOs.Business;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Common;
using Videx.Domain.Entities;
using Videx.Domain.Enums;
using Videx.Domain.Interfaces;

namespace Videx.Infrastructure.Services;

public class BusinessService : IBusinessService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;

    public BusinessService(IUnitOfWork uow, IMapper mapper)
    {
        _uow = uow;
        _mapper = mapper;
    }

    public async Task<Result<BusinessDto>> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var business = await _uow.Repository<Business>().Query()
            .Include(b => b.StoreLocations)
            .Include(b => b.Videos)
            .FirstOrDefaultAsync(b => b.Id == id, ct);

        if (business == null) return Result<BusinessDto>.Failure("Business not found.");
        return Result<BusinessDto>.Success(_mapper.Map<BusinessDto>(business));
    }

    public async Task<Result<PagedResult<BusinessDto>>> GetAllAsync(int page, int pageSize, string? search, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        // Build non-materialised IQueryable sets so EF Core translates them to
        // correlated subqueries — more reliable with Npgsql's uuid type inference.
        var activeSubBizIds = _uow.Repository<Subscription>().Query()
            .Where(s => s.Status == SubscriptionStatus.Active)
            .Select(s => s.BusinessId);

        // Grace period: 7 days after the system cancels or expires a subscription.
        // The expiration email promises 7 days of continued access.
        // The system marks auto-cancelled subscriptions as either Expired or Cancelled,
        // so both statuses are included here.
        var graceCutoff = now.AddDays(-7);
        var gracePeriodBizIds = _uow.Repository<Subscription>().Query()
            .Where(s => (s.Status == SubscriptionStatus.Expired || s.Status == SubscriptionStatus.Cancelled)
                     && s.EndDate.HasValue
                     && s.EndDate.Value >= graceCutoff)
            .Select(s => s.BusinessId);

        var query = _uow.Repository<Business>().Query()
            .Include(b => b.StoreLocations)
            .Include(b => b.Videos)
            .Where(b => b.IsActive && (
                activeSubBizIds.Contains(b.Id) ||
                gracePeriodBizIds.Contains(b.Id) ||
                (b.TrialEndsAt.HasValue && b.TrialEndsAt.Value > now)
            ));

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(b => b.Name.Contains(search) || b.Category.Contains(search));

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(b => b.Name).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var dtos = _mapper.Map<List<BusinessDto>>(items);

        return Result<PagedResult<BusinessDto>>.Success(PagedResult<BusinessDto>.Create(dtos, total, page, pageSize));
    }

    public async Task<Result<PagedResult<BusinessDto>>> GetAllAdminAsync(int page, int pageSize, string? search, CancellationToken ct = default)
    {
        var query = _uow.Repository<Business>().Query()
            .Include(b => b.StoreLocations)
            .Include(b => b.Videos);

        IQueryable<Business> filtered = query;
        if (!string.IsNullOrWhiteSpace(search))
            filtered = filtered.Where(b => b.Name.Contains(search) || b.Category.Contains(search));

        var total = await filtered.CountAsync(ct);
        var items = await filtered.OrderBy(b => b.Name).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var dtos  = _mapper.Map<List<BusinessDto>>(items);

        return Result<PagedResult<BusinessDto>>.Success(PagedResult<BusinessDto>.Create(dtos, total, page, pageSize));
    }

    public async Task<Result<BusinessDto>> GetByOwnerIdAsync(string ownerId, CancellationToken ct = default)
    {
        var business = await _uow.Repository<Business>().Query()
            .Include(b => b.StoreLocations)
            .Include(b => b.Videos)
            .FirstOrDefaultAsync(b => b.OwnerId == ownerId, ct);

        if (business == null) return Result<BusinessDto>.Failure("Business not found.");
        return Result<BusinessDto>.Success(_mapper.Map<BusinessDto>(business));
    }

    public async Task<Result<BusinessDto>> CreateAsync(CreateBusinessDto dto, string ownerId, CancellationToken ct = default)
    {
        var exists = await _uow.Repository<Business>().Query()
            .AnyAsync(b => b.OwnerId == ownerId, ct);
        if (exists) return Result<BusinessDto>.Failure("You already have a business registered.");

        var business = _mapper.Map<Business>(dto);
        business.OwnerId = ownerId;
        business.TrialStartDate = DateTime.UtcNow;
        business.TrialEndsAt = DateTime.UtcNow.AddDays(7);
        await _uow.Repository<Business>().AddAsync(business, ct);
        await _uow.SaveChangesAsync(ct);

        return await GetByIdAsync(business.Id, ct);
    }

    public async Task<Result<BusinessDto>> UpdateAsync(Guid id, UpdateBusinessDto dto, string ownerId, CancellationToken ct = default)
    {
        var business = await _uow.Repository<Business>().GetByIdAsync(id, ct);
        if (business == null) return Result<BusinessDto>.Failure("Business not found.");
        if (business.OwnerId != ownerId) return Result<BusinessDto>.Failure("Unauthorized.");

        _mapper.Map(dto, business);
        business.UpdatedAt = DateTime.UtcNow;
        await _uow.Repository<Business>().UpdateAsync(business, ct);
        await _uow.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    public async Task<Result> DeleteAsync(Guid id, string ownerId, CancellationToken ct = default)
    {
        var business = await _uow.Repository<Business>().GetByIdAsync(id, ct);
        if (business == null) return Result.Failure("Business not found.");
        if (business.OwnerId != ownerId) return Result.Failure("Unauthorized.");

        business.IsDeleted = true;
        business.UpdatedAt = DateTime.UtcNow;
        await _uow.Repository<Business>().UpdateAsync(business, ct);
        await _uow.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result<BusinessDto>> UpdateLogoAsync(Guid id, string logoUrl, string ownerId, CancellationToken ct = default)
    {
        var business = await _uow.Repository<Business>().GetByIdAsync(id, ct);
        if (business == null) return Result<BusinessDto>.Failure("Business not found.");
        if (business.OwnerId != ownerId) return Result<BusinessDto>.Failure("Unauthorized.");

        business.LogoUrl = logoUrl;
        business.UpdatedAt = DateTime.UtcNow;
        await _uow.Repository<Business>().UpdateAsync(business, ct);
        await _uow.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }
}
