using AutoMapper;
using Videx.Application.DTOs.Subscription;
using Videx.Domain.Entities;

namespace Videx.Application.Mappings;

public class SubscriptionMappingProfile : Profile
{
    public SubscriptionMappingProfile()
    {
        CreateMap<Subscription, SubscriptionDto>()
            .ConstructUsing(s => new SubscriptionDto(
                s.Id,
                s.UserId,
                s.BusinessId,
                s.Business != null ? s.Business.Name : string.Empty,
                s.PlanName,
                s.Amount,
                s.Currency,
                s.Status,
                s.StartDate,
                s.EndDate,
                s.NextBillingDate,
                s.PaymentMethod,
                s.CreatedAt
            ));
    }
}
