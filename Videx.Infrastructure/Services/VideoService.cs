using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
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
    private readonly IEmailService _email;
    private readonly ILogger<VideoService> _logger;

    private const string SupportEmail = "support@videxcr.com";

    public VideoService(
        IUnitOfWork uow,
        IMapper mapper,
        IFileStorageService storage,
        ISubscriptionService subscriptionService,
        IEmailService email,
        ILogger<VideoService> logger)
    {
        _uow = uow;
        _mapper = mapper;
        _storage = storage;
        _subscriptionService = subscriptionService;
        _email = email;
        _logger = logger;
    }

    // ── Video file validation ────────────────────────────────────────────────

    /// <summary>
    /// Inspects the first 12 bytes of the file to confirm it is a known video format.
    /// Supported: MP4/MOV/M4V (ftyp), MKV/WebM, MPEG-TS, AVI, FLV, H.264 NAL.
    /// </summary>
    private static (bool ok, string? error) ValidateVideoBytes(IFormFile file)
    {
        if (file.Length == 0)
            return (false, "The file is empty.");

        try
        {
            Span<byte> buf = stackalloc byte[12];
            using var stream = file.OpenReadStream();
            int read = stream.Read(buf);

            if (read < 4)
                return (false, "The file is too small to be a valid video.");

            // MP4 / MOV / M4V / ISOBMFF — 'ftyp' at offset 4
            if (read >= 8 &&
                buf[4] == 0x66 && buf[5] == 0x74 && buf[6] == 0x79 && buf[7] == 0x70)
                return (true, null);

            // MKV / WebM — EBML magic
            if (buf[0] == 0x1A && buf[1] == 0x45 && buf[2] == 0xDF && buf[3] == 0xA3)
                return (true, null);

            // MPEG-TS — 0x47 sync byte (packets are 188 bytes)
            if (buf[0] == 0x47)
                return (true, null);

            // AVI — RIFF header
            if (buf[0] == 0x52 && buf[1] == 0x49 && buf[2] == 0x46 && buf[3] == 0x46)
                return (true, null);

            // FLV
            if (buf[0] == 0x46 && buf[1] == 0x4C && buf[2] == 0x56)
                return (true, null);

            // Raw H.264 / H.265 NAL unit start code
            if (buf[0] == 0x00 && buf[1] == 0x00 && buf[2] == 0x00 && buf[3] == 0x01)
                return (true, null);

            return (false, "The file does not appear to be a valid video (unrecognised format).");
        }
        catch (Exception ex)
        {
            return (false, $"Could not read the file: {ex.Message}");
        }
    }

    /// <summary>
    /// Sends a failure notification to the business owner and to support.
    /// Never throws — errors are only logged.
    /// </summary>
    private async Task NotifyCorruptVideoAsync(
        string ownerEmail,
        string businessName,
        string fileName,
        string reason,
        CancellationToken ct)
    {
        var subject = $"[Videx] Video upload failed — {fileName}";
        var html = $"""
            <div style="font-family:sans-serif;max-width:560px;margin:0 auto;">
              <h2 style="color:#7c3aed;">Video Upload Failed</h2>
              <p>A video could not be uploaded because the file appears to be corrupted
                 or in an unsupported format.</p>
              <table style="border-collapse:collapse;width:100%;">
                <tr><td style="padding:6px 12px;font-weight:bold;">Business</td>
                    <td style="padding:6px 12px;">{businessName}</td></tr>
                <tr style="background:#f5f5f5;">
                    <td style="padding:6px 12px;font-weight:bold;">File</td>
                    <td style="padding:6px 12px;">{fileName}</td></tr>
                <tr><td style="padding:6px 12px;font-weight:bold;">Reason</td>
                    <td style="padding:6px 12px;">{reason}</td></tr>
              </table>
              <p style="margin-top:20px;">Please check the original file and try uploading again.
                 If the problem persists contact <a href="mailto:{SupportEmail}">{SupportEmail}</a>.</p>
            </div>
            """;

        try
        {
            await _email.SendAsync(ownerEmail, subject, html, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send corrupt-video notification to owner {Email}", ownerEmail);
        }

        try
        {
            await _email.SendAsync(SupportEmail, $"[ALERT] {subject}", html, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send corrupt-video notification to support");
        }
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
        if (filter.DateFrom.HasValue) query = query.Where(v => v.RecordedAt >= Utc(filter.DateFrom.Value));
        if (filter.DateTo.HasValue) query = query.Where(v => v.RecordedAt <= Utc(filter.DateTo.Value));
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm)) query = query.Where(v => v.Title.Contains(filter.SearchTerm));

        // Time-of-day filtering (applied after any date constraints)
        // When date + time are both set, combine into an exact DateTime range for full index use.
        // When only time is set (no date), fall back to TimeOfDay comparison.
        if (filter.DateFrom.HasValue && filter.TimeFrom.HasValue)
        {
            var from = Utc(filter.DateFrom.Value.Date.Add(filter.TimeFrom.Value));
            query = query.Where(v => v.RecordedAt >= from);
        }
        else if (filter.TimeFrom.HasValue)
        {
            query = query.Where(v => v.RecordedAt.TimeOfDay >= filter.TimeFrom.Value);
        }

        if (filter.DateTo.HasValue && filter.TimeTo.HasValue)
        {
            var to = Utc(filter.DateTo.Value.Date.Add(filter.TimeTo.Value));
            query = query.Where(v => v.RecordedAt <= to);
        }
        else if (filter.TimeTo.HasValue)
        {
            query = query.Where(v => v.RecordedAt.TimeOfDay <= filter.TimeTo.Value);
        }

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
        // Load business with owner so we have the email for notifications
        var business = await _uow.Repository<Business>().Query()
            .Include(b => b.Owner)
            .FirstOrDefaultAsync(b => b.Id == dto.BusinessId, ct);
        if (business == null) return Result<VideoDto>.Failure("Business not found.");
        if (business.OwnerId != ownerId) return Result<VideoDto>.Failure("Unauthorized.");

        // Allow upload if active subscription OR active free trial
        var hasSubscription = await _subscriptionService.HasActiveSubscriptionAsync(dto.BusinessId, ct);
        var isTrialActive = business.TrialEndsAt.HasValue && business.TrialEndsAt.Value > DateTime.UtcNow;
        if (!hasSubscription && !isTrialActive)
            return Result<VideoDto>.Failure("An active subscription or free trial is required to upload videos.");

        // ── Validate video file integrity (after auth, before upload) ────────
        var (validFile, fileError) = ValidateVideoBytes(file);
        if (!validFile)
        {
            _logger.LogWarning("Rejected corrupt/invalid video '{File}' for business {Biz}: {Err}",
                file.FileName, business.Name, fileError);

            var ownerEmail = business.Owner?.Email ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(ownerEmail))
                await NotifyCorruptVideoAsync(ownerEmail, business.Name, file.FileName, fileError!, ct);

            return Result<VideoDto>.Failure($"The video file could not be processed: {fileError}");
        }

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

    public async Task<Result<int>> DeleteAllByBusinessAsync(Guid businessId, string ownerId, CancellationToken ct = default)
    {
        var business = await _uow.Repository<Business>().GetByIdAsync(businessId, ct);
        if (business == null) return Result<int>.Failure("Business not found.");
        if (business.OwnerId != ownerId) return Result<int>.Failure("Unauthorized.");

        var now   = DateTime.UtcNow;
        var count = await _uow.Repository<Video>().Query()
            .Where(v => v.BusinessId == businessId && !v.IsDeleted)
            .ExecuteUpdateAsync(s => s
                .SetProperty(v => v.IsDeleted,  true)
                .SetProperty(v => v.UpdatedAt,  now),
                ct);

        _logger.LogInformation(
            "DeleteAllByBusiness: soft-deleted {Count} video(s) for business {BusinessId}",
            count, businessId);

        return Result<int>.Success(count);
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

    public async Task<Result<string>> GetStoragePathAsync(Guid id, CancellationToken ct = default)
    {
        var video = await _uow.Repository<Video>().GetByIdAsync(id, ct);
        if (video == null) return Result<string>.Failure("Video not found.");
        return Result<string>.Success(video.StoragePath);
    }

    public async Task<Result<PagedResult<VideoSessionDto>>> GetSessionsAsync(
        VideoFilterDto filter,
        int gapToleranceSeconds = 3,
        CancellationToken ct = default)
    {
        // ── Build the base query (same visibility rules as GetFilteredAsync) ──
        var subscribedBusinessIds = await _uow.Repository<Subscription>().Query()
            .Where(s => s.Status == SubscriptionStatus.Active)
            .Select(s => s.BusinessId).Distinct().ToListAsync(ct);

        var trialBusinessIds = await _uow.Repository<Business>().Query()
            .Where(b => b.TrialEndsAt != null && b.TrialEndsAt > DateTime.UtcNow)
            .Select(b => b.Id).ToListAsync(ct);

        var visibleBusinessIds = subscribedBusinessIds.Union(trialBusinessIds).ToList();

        var query = _uow.Repository<Video>().Query()
            .Include(v => v.Business)
            .Include(v => v.StoreLocation)
            .Include(v => v.Zone)
            .Where(v => v.Status == VideoStatus.Active && visibleBusinessIds.Contains(v.BusinessId));

        // ── Apply filters ──
        if (filter.BusinessId.HasValue)        query = query.Where(v => v.BusinessId        == filter.BusinessId.Value);
        if (filter.StoreLocationId.HasValue)   query = query.Where(v => v.StoreLocationId   == filter.StoreLocationId.Value);
        if (filter.ZoneId.HasValue)            query = query.Where(v => v.ZoneId            == filter.ZoneId.Value);
        if (!string.IsNullOrWhiteSpace(filter.City))
            query = query.Where(v => v.StoreLocation != null && v.StoreLocation.City == filter.City);
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            query = query.Where(v => v.Title.Contains(filter.SearchTerm));

        // Date + time combined for index-friendly filtering
        if (filter.DateFrom.HasValue && filter.TimeFrom.HasValue)
            query = query.Where(v => v.RecordedAt >= Utc(filter.DateFrom.Value.Date.Add(filter.TimeFrom.Value)));
        else if (filter.DateFrom.HasValue)
            query = query.Where(v => v.RecordedAt >= Utc(filter.DateFrom.Value.Date));
        else if (filter.TimeFrom.HasValue)
            query = query.Where(v => v.RecordedAt.TimeOfDay >= filter.TimeFrom.Value);

        if (filter.DateTo.HasValue && filter.TimeTo.HasValue)
            query = query.Where(v => v.RecordedAt <= Utc(filter.DateTo.Value.Date.Add(filter.TimeTo.Value)));
        else if (filter.DateTo.HasValue)
            query = query.Where(v => v.RecordedAt < Utc(filter.DateTo.Value.Date.AddDays(1)));
        else if (filter.TimeTo.HasValue)
            query = query.Where(v => v.RecordedAt.TimeOfDay <= filter.TimeTo.Value);

        // Fetch all matching videos ordered for grouping (zone first, then time)
        var videos = await query
            .OrderBy(v => v.ZoneId)
            .ThenBy(v => v.RecordedAt)
            .ToListAsync(ct);

        // ── Group consecutive videos into sessions ──
        var sessions = GroupIntoSessions(videos, gapToleranceSeconds);

        // ── Paginate at the session level ──
        var totalSessions = sessions.Count;
        var pagedSessions = sessions
            .OrderByDescending(s => s.StartTime)
            .Skip((filter.PageNumber - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToList();

        return Result<PagedResult<VideoSessionDto>>.Success(
            PagedResult<VideoSessionDto>.Create(pagedSessions, totalSessions, filter.PageNumber, filter.PageSize));
    }

    // ── Session grouping ─────────────────────────────────────────────────────

    private static List<VideoSessionDto> GroupIntoSessions(
        IReadOnlyList<Video> orderedVideos,
        int gapToleranceSeconds)
    {
        var sessions = new List<VideoSessionDto>();
        if (orderedVideos.Count == 0) return sessions;

        // Videos are already ordered by ZoneId then RecordedAt
        var i = 0;
        while (i < orderedVideos.Count)
        {
            var first = orderedVideos[i];
            var segment = new List<Video> { first };

            // Extend the session as long as the next video is from the same zone
            // and starts within gapToleranceSeconds of the current segment's end
            while (i + 1 < orderedVideos.Count)
            {
                var current = segment[^1];
                var next    = orderedVideos[i + 1];

                // Different zone → start a new session
                if (next.ZoneId != current.ZoneId) break;

                // Compute gap between current segment end and next segment start
                var currentEnd = current.RecordedAt.AddSeconds(
                    current.DurationSeconds > 0 ? current.DurationSeconds : 0);
                var gapSeconds = (next.RecordedAt - currentEnd).TotalSeconds;

                // Allow a small negative gap (overlap) or positive gap within tolerance
                if (gapSeconds >= -gapToleranceSeconds && gapSeconds <= gapToleranceSeconds)
                {
                    segment.Add(next);
                    i++;
                }
                else break;
            }

            sessions.Add(BuildSession(segment));
            i++;
        }

        return sessions;
    }

    private static VideoSessionDto BuildSession(List<Video> segments)
    {
        var first = segments[0];
        var last  = segments[^1];

        var totalSeconds = segments.Sum(v => v.DurationSeconds);
        var endTime      = last.RecordedAt.AddSeconds(last.DurationSeconds > 0 ? last.DurationSeconds : 0);

        // Build a readable title: "{ZoneName} · {StartTime:HH:mm} – {EndTime:HH:mm}"
        var zoneName  = first.Zone?.Name ?? "Unknown";
        var startStr  = first.RecordedAt.ToString("HH:mm");
        var endStr    = endTime != first.RecordedAt ? endTime.ToString("HH:mm") : string.Empty;
        var timeRange = string.IsNullOrEmpty(endStr) ? startStr : $"{startStr} – {endStr}";
        var title     = $"{zoneName} · {first.RecordedAt:yyyy-MM-dd} · {timeRange}";

        return new VideoSessionDto(
            Id:                   first.Id,
            VideoIds:             segments.Select(v => v.Id).ToList(),
            Title:                title,
            BusinessId:           first.BusinessId,
            BusinessName:         first.Business?.Name ?? string.Empty,
            StoreLocationId:      first.StoreLocationId,
            StoreLocationName:    first.StoreLocation?.Name,
            City:                 first.StoreLocation?.City,
            ZoneId:               first.ZoneId,
            ZoneName:             first.Zone?.Name,
            StartTime:            first.RecordedAt,
            EndTime:              endTime,
            TotalDurationSeconds: totalSeconds,
            SegmentCount:         segments.Count,
            TotalViewCount:       segments.Sum(v => v.ViewCount)
        );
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

    /// <summary>
    /// Npgsql requires DateTimeKind.Utc for timestamptz columns.
    /// Model-bound DateTime values arrive as Kind=Unspecified — this ensures they're treated as UTC.
    /// </summary>
    private static DateTime Utc(DateTime dt) =>
        dt.Kind == DateTimeKind.Utc ? dt : DateTime.SpecifyKind(dt, DateTimeKind.Utc);
}
