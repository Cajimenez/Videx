using Videx.Application.DTOs.Comment;
using Videx.Domain.Common;

namespace Videx.Application.Interfaces.Services;

public interface ICommentService
{
    Task<Result<IReadOnlyList<CommentDto>>> GetByVideoIdAsync(Guid videoId, CancellationToken ct = default);
    Task<Result<CommentDto>> CreateAsync(CreateCommentDto dto, string userId, CancellationToken ct = default);
    Task<Result> DeleteAsync(Guid id, string userId, CancellationToken ct = default);
}
