using AutoMapper;
using Videx.Application.DTOs.Business;
using Videx.Domain.Entities;

namespace Videx.Application.Mappings;

public class BusinessMappingProfile : Profile
{
    public BusinessMappingProfile()
    {
        CreateMap<Business, BusinessDto>()
            .ConstructUsing(s => new BusinessDto(
                s.Id,
                s.Name,
                s.Description,
                s.Category,
                s.LogoUrl,
                s.Website,
                s.Phone,
                s.Email,
                s.IsActive,
                s.IsVerified,
                s.OwnerId,
                s.StoreLocations != null ? s.StoreLocations.Count : 0,
                s.Videos != null ? s.Videos.Count : 0,
                s.CreatedAt,
                s.TrialStartDate,
                s.TrialEndsAt,
                s.IsTrialActive
            ));

        CreateMap<CreateBusinessDto, Business>()
            .ForMember(d => d.Name, o => o.MapFrom(s => s.Name))
            .ForMember(d => d.Description, o => o.MapFrom(s => s.Description))
            .ForMember(d => d.Category, o => o.MapFrom(s => s.Category))
            .ForMember(d => d.Website, o => o.MapFrom(s => s.Website))
            .ForMember(d => d.Phone, o => o.MapFrom(s => s.Phone))
            .ForMember(d => d.Email, o => o.MapFrom(s => s.Email));

        CreateMap<UpdateBusinessDto, Business>()
            .ForMember(d => d.Name, o => o.MapFrom(s => s.Name))
            .ForMember(d => d.Description, o => o.MapFrom(s => s.Description))
            .ForMember(d => d.Category, o => o.MapFrom(s => s.Category))
            .ForMember(d => d.Website, o => o.MapFrom(s => s.Website))
            .ForMember(d => d.Phone, o => o.MapFrom(s => s.Phone))
            .ForMember(d => d.Email, o => o.MapFrom(s => s.Email));
    }
}
