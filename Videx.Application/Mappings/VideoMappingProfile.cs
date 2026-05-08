using AutoMapper;
using Videx.Application.DTOs.Video;
using Videx.Domain.Entities;

namespace Videx.Application.Mappings;

public class VideoMappingProfile : Profile
{
    public VideoMappingProfile()
    {
        CreateMap<Video, VideoDto>()
            .ConstructUsing(s => new VideoDto(
                s.Id,
                s.Title,
                s.Description,
                s.FileName,
                s.StoragePath,
                s.ThumbnailPath,
                s.FileSizeBytes,
                s.DurationSeconds,
                s.RecordedAt,
                s.Status,
                s.ViewCount,
                s.BusinessId,
                s.Business != null ? s.Business.Name : string.Empty,
                s.StoreLocationId,
                s.StoreLocation != null ? s.StoreLocation.Name : null,
                s.StoreLocation != null ? s.StoreLocation.City : null,
                s.ZoneId,
                s.Zone != null ? s.Zone.Name : null,
                s.CreatedAt
            ));
    }
}
