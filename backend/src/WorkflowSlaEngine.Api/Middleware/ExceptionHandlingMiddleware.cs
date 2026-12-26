using Microsoft.AspNetCore.Mvc;
using WorkflowSlaEngine.Domain.Exceptions;

namespace WorkflowSlaEngine.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await WriteProblemAsync(context, ex);
        }
    }

    private async Task WriteProblemAsync(HttpContext context, Exception exception)
    {
        var (status, title) = exception switch
        {
            ValidationFailedException => (StatusCodes.Status400BadRequest, "Validation failed"),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden"),
            NotFoundException => (StatusCodes.Status404NotFound, "Not found"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict"),
            DomainException => (StatusCodes.Status400BadRequest, "Request could not be processed"),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected error")
        };

        if (status >= 500)
        {
            _logger.LogError(exception, "Unhandled exception");
        }
        else
        {
            _logger.LogWarning(exception, "Handled domain exception: {Title}", title);
        }

        if (context.Response.HasStarted)
        {
            throw exception;
        }

        context.Response.Clear();
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";

        if (exception is ValidationFailedException validation)
        {
            var problem = new ValidationProblemDetails(validation.Errors.ToDictionary())
            {
                Title = title,
                Status = status,
                Detail = validation.Message,
                Type = "https://tools.ietf.org/html/rfc7807"
            };
            await context.Response.WriteAsJsonAsync(problem, context.RequestAborted);
            return;
        }

        var details = new ProblemDetails
        {
            Title = title,
            Status = status,
            Detail = status >= 500 ? "An unexpected error occurred." : exception.Message,
            Type = "https://tools.ietf.org/html/rfc7807"
        };
        await context.Response.WriteAsJsonAsync(details, context.RequestAborted);
    }
}
