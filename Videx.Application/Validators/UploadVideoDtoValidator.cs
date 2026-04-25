using FluentValidation;
using Videx.Application.DTOs.Video;

namespace Videx.Application.Validators;

public class UploadVideoDtoValidator : AbstractValidator<UploadVideoDto>
{
    public UploadVideoDtoValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.BusinessId).NotEmpty();
        RuleFor(x => x.RecordedAt).NotEmpty().LessThanOrEqualTo(DateTime.UtcNow.AddMinutes(5))
            .WithMessage("Recorded date cannot be in the future.");
    }
}
