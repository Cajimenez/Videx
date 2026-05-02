using Videx.Domain.Enums;

namespace Videx.Domain.Entities;

public class Video : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string StoragePath { get; set; } = string.Empty;
    public string? ThumbnailPath { get; set; }
    public long FileSizeBytes { get; set; }
    public int DurationSeconds { get; set; }
    public string ContentType { get; set; } = "video/mp4";
    public DateTime RecordedAt { get; set; }
    public VideoStatus Status { get; set; } = VideoStatus.Processing;
    public long ViewCount { get; set; } = 0;

    // FKs
    public Guid BusinessId { get; set; }
    public Business Business { get; set; } = null!;

    public Guid? StoreLocationId { get; set; }
    public StoreLocation? StoreLocation { get; set; }

    public Guid? ZoneId { get; set; }
    public Zone? Zone { get; set; }

    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
