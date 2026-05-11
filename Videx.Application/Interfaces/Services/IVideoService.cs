using Videx.Application.DTOs.Video;
using Videx.Domain.Common;
using Microsoft.AspNetCore.Http;

namespace Videx.Application.Interfaces.Services;

public interface IVideoService
{
    Task<Result<VideoDto>> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Result<PagedResult<VideoDto>>> GetFilteredAsync(VideoFilterDto filter, CancellationToken ct = default);
    Task<Result<IReadOnlyList<VideoDto>>> GetByBusinessIdAsync(Guid businessId, CancellationToken ct = default);
    Task<Result<VideoDto>> UploadAsync(IFormFile file, UploadVideoDto dto, string ownerId, CancellationToken ct = default);
    Task<Result<VideoDto>> UpdateAsync(Guid id, UploadVideoDto dto, string ownerId, CancellationToken ct = default);
    Task<Result> DeleteAsync(Guid id, string ownerId, CancellationToken ct = default);

    /// <summary>
    /// Soft-deletes every video that belongs to the given business.
    /// Caller must own the business. Returns the number of videos deleted.
    /// </summary>
    Task<Result<int>> DeleteAllByBusinessAsync(Guid businessId, string ownerId, CancellationToken ct = default);
    Task<Result> IncrementViewCountAsync(Guid id, CancellationToken ct = default);
    Task<Result<string>> GetVideoStreamUrlAsync(Guid id, CancellationToken ct = default);
    /// <summary>Returns the raw storage key (used by the proxy stream endpoint).</summary>
    Task<Result<string>> GetStoragePathAsync(Guid id, CancellationToken ct = default);
    Task<Result<VideoDto>> RegisterFromStorageAsync(RegisterVideoDto dto, string ownerId, CancellationToken ct = default);

    /// <summary>
    /// Returns videos grouped into continuous playback sessions.
    /// Consecutive videos from the same zone (gap ≤ toleranceSeconds) are merged into one session.
    /// Used by the public browse page.
    /// </summary>
    Task<Result<PagedResult<VideoSessionDto>>> GetSessionsAsync(
        VideoFilterDto filter,
        int gapToleranceSeconds = 3,
        CancellationToken ct = default);
}
