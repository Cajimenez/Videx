namespace Videx.Application.DTOs.Comment;

public record CommentDto(
    Guid Id,
    string Content,
    string UserId,
    string UserFullName,
    Guid VideoId,
    DateTime CreatedAt
);
