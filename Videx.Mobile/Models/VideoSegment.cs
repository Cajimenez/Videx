namespace Videx.Mobile.Models;

public class VideoSegment
{
    public string? HlsUrl { get; set; }
    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public double? Duration { get; set; }

    public string DurationLabel => Duration.HasValue
        ? TimeSpan.FromSeconds(Duration.Value).ToString(@"mm\:ss")
        : "--:--";

    public string TimeLabel => StartTime.HasValue
        ? StartTime.Value.ToLocalTime().ToString("HH:mm:ss")
        : "";
}

public class TimelineSegment
{
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public double Duration { get; set; }
}
