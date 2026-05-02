using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Videx.Application.DTOs.Video;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Common;
using Videx.Domain.Entities;
using Videx.Domain.Enums;
using Videx.Domain.Interfaces;

namespace Videx.Infrastructure.Services;

public class VideoService : IVideoService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly IFileStorageService _storage;
    private readonly ISubscriptionService _subscriptionService;

    public VideoService(IUnitOfWork uow, IMapper mapper, IFileStorageService storage, ISubscriptionService subscriptionService)
    {
        _uow = uow;
        _mapper = mapper;
        _storage = storage;
        _subscriptionService = subscriptionService;
    }

    public async Task<Result<VideoDto>> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var video = await _uow.Repository<Video>().Query()
            .Include(v => v.Business)
            .Include(v => v.StoreLocation)
            .Include(v => v.Zone)
            .FirstOrDefaultAsync(v => v.Id == id, ct);
        if (video == null) return Result<VideoDto>.Failure("Video not found.");
        return Result<VideoDto>.Success(_mapper.Map<VideoDto>(video));
    }

    public async Task<Result<PagedResult<VideoDto>>> GetFilteredAsync(VideoFilterDto filter, CancellationToken ct = default)
    {
        // Show videos from businesses with active subscription OR active free trial
        var subscribedBusinessIds = await _uow.Repository<Subscription>().Query()
            .Where(s => s.Status == SubscriptionStatus.Active)
            .Select(s => s.BusinessId)
            .Distinct()
            .ToListAsync(ct);

        var trialBusinessIds = await _uow.Repository<Business>().Query()
            .Where(b => b.TrialEndsAt != null && b.TrialEndsAt > DateTime.UtcNow)
            .Select(b => b.Id)
            .ToListAsync(ct);

        var visibleBusinessIds = subscribedBusinessIds.Union(trialBusinessIds).ToList();

        var query = _uow.Repository<Video>().Query()
            .Include(v => v.Business)
            .Include(v => v.StoreLocation)
            .Include(v => v.Zone)
            .Where(v => v.Status == VideoStatus.Active && visibleBusinessIds.Contains(v.BusinessId));

        if (filter.BusinessId.HasValue) query = query.Where(v => v.BusinessId == filter.BusinessId.Value);
        if (filter.StoreLocationId.HasValue) query = query.Where(v => v.StoreLocationId == filter.StoreLocationId.Value);
        if (filter.ZoneId.HasValue) query = query.Where(v => v.ZoneId == filter.ZoneId.Value);
        if (!string.IsNullOrWhiteSpace(filter.City)) query = query.Where(v => v.StoreLocation != null && v.StoreLocation.City == filter.City);
        if (filter.DateFrom.HasValue) query = query.Where(v => v.RecordedAt >= filter.DateFrom.Value);
        if (filter.DateTo.HasValue) query = query.Where(v => v.RecordedAt <= filter.DateTo.Value);
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm)) query = query.Where(v => v.Title.Contains(filter.SearchTerm));

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(v => v.RecordedAt)
            .Skip((filter.PageNumber - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(ct);

        var dtos = _mapper.Map<List<VideoDto>>(items);
        return Result<PagedResult<VideoDto>>.Success(PagedResult<VideoDto>.Create(dtos, total, filter.PageNumber, filter.PageSize));
    }

    public async Task<Result<IReadOnlyList<VideoDto>>> GetByBusinessIdAsync(Guid businessId, CancellationToken ct = default)
    {
        var videos = await _uow.Repository<Video>().Query()
            .Include(v => v.Business)
            .Include(v => v.StoreLocation)
            .Include(v => v.Zone)
            .Where(v => v.BusinessId == businessId)
            .OrderByDescending(v => v.RecordedAt)
            .ToListAsync(ct);
        return Result<IReadOnlyList<VideoDto>>.Success(_mapper.Map<List<VideoDto>>(videos));
    }

    public async Task<Result<VideoDto>> UploadAsync(IFormFile file, UploadVideoDto dto, string ownerId, CancellationToken ct = default)
    {
        var business = await _uow.Repository<Business>().GetByIdAsync(dto.BusinessId, ct);
        if (business == null) return Result<VideoDto>.Failure("Business not found.");
        if (business.OwnerId != ownerId) return Result<VideoDto>.Failure("Unauthorized.");

        // Allow upload if active subscription OR active free trial
        var hasSubscription = await _subscriptionService.HasActiveSubscriptionAsync(dto.BusinessId, ct);
        var isTrialActive = business.TrialEndsAt.HasValue && business.TrialEndsAt.Value > DateTime.UtcNow;
        if (!hasSubscription && !isTrialActive)
            return Result<VideoDto>.Failure("An active subscription or free trial is required to upload videos.");

        // Validate zone belongs to the given location
        if (dto.ZoneId.HasValue)
        {
            var zone = await _uow.Repository<Zone>().GetByIdAsync(dto.ZoneId.Value, ct);
            if (zone == null) return Result<VideoDto>.Failure("Zone not found.");
            if (zone.StoreLocationId != dto.StoreLocationId)
                return Result<VideoDto>.Failure("Zone does not belong to the specified store location.");
        }

        var storagePath = await _storage.UploadVideoAsync(file, $"videos/{dto.BusinessId}", ct);

        var video = new Video
        {
            Title = dto.Title,
            Description = dto.Description,
            FileName = file.FileName,
            StoragePath = storagePath,
            FileSizeBytes = file.Length,
            ContentType = file.ContentType,
            RecordedAt = dto.RecordedAt,
            BusinessId = dto.BusinessId,
            StoreLocationId = dto.StoreLocationId,
            ZoneId = dto.ZoneId,
            Status = VideoStatus.Active
        };

        await _uow.Repository<Video>().AddAsync(video, ct);
        await _uow.SaveChangesAsync(ct);

        return await GetByIdAsync(video.Id, ct);
    }

    public async Task<Result<VideoDto>> UpdateAsync(Guid id, UploadVideoDto dto, string ownerId, CancellationToken ct = default)
    {
        var video = await _uow.Repository<Video>().Query()
            .Include(v => v.Business)
            .FirstOrDefaultAsync(v => v.Id == id, ct);
        if (video == null) return Result<VideoDto>.Failure("Video not found.");
        if (video.Business.OwnerId != ownerId) return Result<VideoDto>.Failure("Unauthorized.");

        // Validate zone belongs to the given location
        if (dto.ZoneId.HasValue)
        {
            var zone = await _uow.Repository<Zone>().GetByIdAsync(dto.ZoneId.Value, ct);
            if (zone == null) return Result<VideoDto>.Failure("Zone not found.");
            if (zone.StoreLocationId != dto.StoreLocationId)
                return Result<VideoDto>.Failure("Zone does not belong to the specified store location.");
        }

        video.Title = dto.Title;
        video.Description = dto.Description;
        video.RecordedAt = dto.RecordedAt;
        video.StoreLocationId = dto.StoreLocationId;
        video.ZoneId = dto.ZoneId;
        video.UpdatedAt = DateTime.UtcNow;

        await _uow.Repository<Video>().UpdateAsync(video, ct);
        await _uow.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task<Result> DeleteAsync(Guid id, string ownerId, CancellationToken ct = default)
    {
        var video = await _uow.Repository<Video>().Query()
            .Include(v => v.Business)
            .FirstOrDefaultAsync(v => v.Id == id, ct);
        if (video == null) return Result.Failure("Video not found.");
        if (video.Business.OwnerId != ownerId) return Result.Failure("Unauthorized.");

        video.IsDeleted = true;
        video.UpdatedAt = DateTime.UtcNow;
        await _uow.Repository<Video>().UpdateAsync(video, ct);
        await _uow.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> IncrementViewCountAsync(Guid id, CancellationToken ct = default)
    {
        var video = await _uow.Repository<Video>().GetByIdAsync(id, ct);
        if (video == null) return Result.Failure("Video not found.");
        video.ViewCount++;
        await _uow.Repository<Video>().UpdateAsync(video, ct);
        await _uow.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result<string>> GetVideoStreamUrlAsync(Guid id, CancellationToken ct = default)
    {
        var video = await _uow.Repository<Video>().GetByIdAsync(id, ct);
        if (video == null) return Result<string>.Failure("Video not found.");
        await IncrementViewCountAsync(id, ct);
        return Result<string>.Success(_storage.GetPublicUrl(video.StoragePath));
    }

    public async Task<Result<VideoDto>> RegisterFromStorageAsync(RegisterVideoDto dto, string ownerId, CancellationToken ct = default)
    {
        var business = await _uow.Repository<Business>().GetByIdAsync(dto.BusinessId, ct);
        if (business == null) return Result<VideoDto>.Failure("Business not found.");
        if (business.OwnerId != ownerId) return Result<VideoDto>.Failure("Unauthorized.");

        // Verify subscription or trial
        var hasSubscription = await _subscriptionService.HasActiveSubscriptionAsync(dto.BusinessId, ct);
        var isTrialActive = business.TrialEndsAt.HasValue && business.TrialEndsAt.Value > DateTime.UtcNow;
        if (!hasSubscription && !isTrialActive)
            return Result<VideoDto>.Failure("An active subscription or free trial is required.");

        // Prevent duplicate registration of the same file
        var exists = await _uow.Repository<Video>().Query()
            .AnyAsync(v => v.StoragePath == dto.StoragePath, ct);
        if (exists) return Result<VideoDto>.Failure("A video with this storage path already exists.");

        // Validate zone belongs to the given location
        if (dto.ZoneId.HasValue)
        {
            var zone = await _uow.Repository<Zone>().GetByIdAsync(dto.ZoneId.Value, ct);
            if (zone == null) return Result<VideoDto>.Failure("Zone not found.");
            if (zone.StoreLocationId != dto.StoreLocationId)
                return Result<VideoDto>.Failure("Zone does not belong to the specified store location.");
        }

        var video = new Video
        {
            Title         = dto.Title,
            Description   = dto.Description,
            FileName      = dto.FileName,
            StoragePath   = dto.StoragePath,
            FileSizeBytes = dto.FileSizeBytes,
            DurationSeconds = dto.DurationSeconds,
            ContentType   = dto.ContentType,
            RecordedAt    = dto.RecordedAt,
            BusinessId    = dto.BusinessId,
            StoreLocationId = dto.StoreLocationId,
            ZoneId        = dto.ZoneId,
            Status        = VideoStatus.Active
        };

        await _uow.Repository<Video>().AddAsync(video, ct);
        await _uow.SaveChangesAsync(ct);
        return await GetByIdAsync(video.Id, ct);
    }
}
