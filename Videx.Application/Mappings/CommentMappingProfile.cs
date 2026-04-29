using AutoMapper;
using Videx.Application.DTOs.Comment;
using Videx.Domain.Entities;

namespace Videx.Application.Mappings;

public class CommentMappingProfile : Profile
{
    public CommentMappingProfile()
    {
        CreateMap<Comment, CommentDto>()
            .ConstructUsing(s => new CommentDto(
                s.Id,
                s.Content,
                s.UserId,
                s.User != null ? $"{s.User.FirstName} {s.User.LastName}".Trim() : "Unknown",
                s.User != null ? s.User.ProfilePictureUrl : null,
                s.VideoId,
                s.CreatedAt,
                s.IsGif
            ));
    }
}
