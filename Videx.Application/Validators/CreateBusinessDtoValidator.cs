using FluentValidation;
using Videx.Application.DTOs.Business;

namespace Videx.Application.Validators;

public class CreateBusinessDtoValidator : AbstractValidator<CreateBusinessDto>
{
    public CreateBusinessDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Website).MaximumLength(500)
            .Must(w => string.IsNullOrEmpty(w) || Uri.TryCreate(w, UriKind.Absolute, out _))
            .WithMessage("Website must be a valid URL.");
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrEmpty(x.Email));
        RuleFor(x => x.Phone).MaximumLength(30);
    }
}
