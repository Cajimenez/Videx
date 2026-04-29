namespace Videx.Application.DTOs.Comment;

public record CommentDto(
    Guid Id,
    string Content,
    string UserId,
    string UserFullName,
    string? UserProfilePictureUrl,
    Guid VideoId,
    DateTime CreatedAt,
    bool IsGif = false
);
