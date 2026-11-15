namespace Videx.Application.DTOs.Ocs;

public record OcsPlaybackDto(
    string Url,
    int    Offset,
    string Start,
    string End);
