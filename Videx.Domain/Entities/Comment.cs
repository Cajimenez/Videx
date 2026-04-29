namespace Videx.Domain.Entities;

public class Comment : BaseEntity
{
    public string Content { get; set; } = string.Empty;
    public bool IsGif { get; set; } = false;
    public string UserId { get; set; } = string.Empty;
    public Guid VideoId { get; set; }

    public ApplicationUser User { get; set; } = null!;
    public Video Video { get; set; } = null!;
}
