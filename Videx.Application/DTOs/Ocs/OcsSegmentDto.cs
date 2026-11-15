namespace Videx.Application.DTOs.Ocs;

public record OcsSegmentDto(
    string  Url,
    string  Start,
    string  End,
    int     Duration,
    string? Thumb = null);
