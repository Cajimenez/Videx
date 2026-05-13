using AutoMapper;
using Videx.Application.DTOs.Zone;
using Videx.Domain.Entities;

namespace Videx.Application.Mappings;

public class ZoneMappingProfile : Profile
{
    public ZoneMappingProfile()
    {
        CreateMap<Zone, ZoneDto>()
            .ConstructUsing(z => new ZoneDto(
                z.Id,
                z.Name,
                z.Description,
                z.IsActive,
                z.StoreLocationId,
                z.StoreLocation != null ? z.StoreLocation.Name : string.Empty,
                z.CreatedAt,
                z.CameraSlug
            ));

        CreateMap<CreateZoneDto, Zone>()
            .ForMember(dest => dest.Name,        opt => opt.MapFrom(src => src.Name))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description))
            .ForMember(dest => dest.CameraSlug,  opt => opt.MapFrom(src => src.CameraSlug));
    }
}
