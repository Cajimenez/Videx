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
    Task<Result> IncrementViewCountAsync(Guid id, CancellationToken ct = default);
    Task<Result<string>> GetVideoStreamUrlAsync(Guid id, CancellationToken ct = default);
    /// <summary>Returns the raw storage key (used by the proxy stream endpoint).</summary>
    Task<Result<string>> GetStoragePathAsync(Guid id, CancellationToken ct = default);
    Task<Result<VideoDto>> RegisterFromStorageAsync(RegisterVideoDto dto, string ownerId, CancellationToken ct = default);
}
