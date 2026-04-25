using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Videx.API.Filters;

public class ValidationFilter : IAsyncActionFilter
{
    private readonly IServiceProvider _services;

    public ValidationFilter(IServiceProvider services) => _services = services;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var arg in context.ActionArguments.Values)
        {
            if (arg == null) continue;
            var validatorType = typeof(IValidator<>).MakeGenericType(arg.GetType());
            var validator = _services.GetService(validatorType) as IValidator;
            if (validator == null) continue;

            var validationContext = new ValidationContext<object>(arg);
            var result = await validator.ValidateAsync(validationContext);

            if (!result.IsValid)
            {
                context.Result = new BadRequestObjectResult(new
                {
                    errors = result.Errors.Select(e => e.ErrorMessage).ToList()
                });
                return;
            }
        }

        await next();
    }
}
