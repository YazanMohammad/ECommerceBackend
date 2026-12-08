using FluentValidation;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ECommerceBackend.API.Middleware;

public sealed class RequestValidationFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var failures = new List<FluentValidation.Results.ValidationFailure>();
        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument == null) continue;
            // Prefer an exact validator; otherwise inherit the nearest base DTO's rules.
            for (Type? type = argument.GetType(); type != null && type != typeof(object); type = type.BaseType)
            {
                var validators = context.HttpContext.RequestServices.GetServices(typeof(IValidator<>).MakeGenericType(type))
                    .OfType<IValidator>().ToArray();
                if (validators.Length == 0) continue;
                foreach (var validator in validators)
                {
                    var result = await validator.ValidateAsync(new ValidationContext<object>(argument), context.HttpContext.RequestAborted);
                    failures.AddRange(result.Errors);
                }
                break;
            }
        }
        if (failures.Count > 0) throw new ValidationException(failures);
        await next();
    }
}
