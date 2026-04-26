namespace Videx.Application.DTOs.Comment;

public record CreateCommentDto(Guid VideoId, string Content);
