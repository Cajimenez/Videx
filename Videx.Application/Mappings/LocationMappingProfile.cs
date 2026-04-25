using AutoMapper;
using Videx.Application.DTOs.Location;
using Videx.Domain.Entities;

namespace Videx.Application.Mappings;

public class LocationMappingProfile : Profile
{
    public LocationMappingProfile()
    {
        CreateMap<StoreLocation, StoreLocationDto>()
            .ConstructUsing(s => new StoreLocationDto(
                s.Id,
                s.Name,
                s.Address,
                s.City,
                s.State,
                s.Country,
                s.PostalCode,
                s.Latitude,
                s.Longitude,
                s.IsActive,
                s.BusinessId,
                s.Business != null ? s.Business.Name : string.Empty,
                s.CreatedAt
            ));

        CreateMap<CreateStoreLocationDto, StoreLocation>()
            .ForMember(d => d.Name, o => o.MapFrom(s => s.Name))
            .ForMember(d => d.Address, o => o.MapFrom(s => s.Address))
            .ForMember(d => d.City, o => o.MapFrom(s => s.City))
            .ForMember(d => d.State, o => o.MapFrom(s => s.State))
            .ForMember(d => d.Country, o => o.MapFrom(s => s.Country))
            .ForMember(d => d.PostalCode, o => o.MapFrom(s => s.PostalCode))
            .ForMember(d => d.Latitude, o => o.MapFrom(s => s.Latitude))
            .ForMember(d => d.Longitude, o => o.MapFrom(s => s.Longitude));
    }
}
