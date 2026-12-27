using QuickBite.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace QuickBite.Api.ErrorHandling;

/// <summary>The one place where exceptions become HTTP responses, so controllers need no try/catch.</summary>
public class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var status = exception switch
        {
            NotFoundException => StatusCodes.Status404NotFound,
            ConflictException => StatusCodes.Status409Conflict,
            BusinessRuleException => StatusCodes.Status422UnprocessableEntity,
            BadHttpRequestException badRequest => badRequest.StatusCode, // e.g. 413 body too large
            _ => StatusCodes.Status500InternalServerError
        };

        var expected = exception is DomainException or BadHttpRequestException;
        if (!expected)
        {
            logger.LogError(exception, "Unexpected error on {Method} {Path}",
                context.Request.Method, context.Request.Path.Value);
        }

        var problem = new ProblemDetails
        {
            Status = status,
            // Internal error text is never sent to the caller.
            Detail = expected ? exception.Message : "An unexpected error occurred."
        };

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem
        });
    }
}
