using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace QuickBite.Api.Filters;

/// <summary>Runs the FluentValidation validator of each argument before the action, and answers 400.</summary>
public class ValidationFilter(ProblemDetailsFactory problems) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var errors = new ModelStateDictionary();

        foreach (var parameter in context.ActionDescriptor.Parameters)
        {
            context.ActionArguments.TryGetValue(parameter.Name, out var argument);

            if (argument is null)
            {
                if (parameter.BindingInfo?.BindingSource == BindingSource.Body)
                    errors.AddModelError(parameter.Name, "A request body is required.");
                continue;
            }

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (context.HttpContext.RequestServices.GetService(validatorType) is not IValidator validator) continue;

            var result = await validator.ValidateAsync(
                new ValidationContext<object>(argument), context.HttpContext.RequestAborted);

            foreach (var error in result.Errors)
                errors.AddModelError(error.PropertyName, error.ErrorMessage);
        }

        if (!errors.IsValid)
        {
            context.Result = new BadRequestObjectResult(
                problems.CreateValidationProblemDetails(context.HttpContext, errors));
            return;
        }

        await next();
    }
}
