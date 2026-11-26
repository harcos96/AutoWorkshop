using AutoWorkshop.Api.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace AutoWorkshop.Api.Middleware;

/// <summary>
/// Centralized exception handler converting domain and unhandled exceptions into
/// RFC 7807 <see cref="ProblemDetails"/> / <see cref="ValidationProblemDetails"/> responses.
/// </summary>
public sealed class WorkshopExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<WorkshopExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ProblemDetails problemDetails = CreateProblemDetails(httpContext, exception);

        if (problemDetails.Status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(
                exception,
                "Unhandled exception occurred while processing {Method} {Path}",
                httpContext.Request.Method,
                httpContext.Request.Path);
        }
        else
        {
            logger.LogWarning(
                "Domain rule error ({StatusCode}) on {Method} {Path}: {Message}",
                problemDetails.Status,
                httpContext.Request.Method,
                httpContext.Request.Path,
                exception.Message);
        }

        httpContext.Response.StatusCode = problemDetails.Status ?? StatusCodes.Status500InternalServerError;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problemDetails
        });
    }

    private static ProblemDetails CreateProblemDetails(HttpContext httpContext, Exception exception) =>
        exception switch
        {
            EntityNotFoundException notFound => new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Az erőforrás nem található",
                Detail = notFound.Message,
                Instance = httpContext.Request.Path
            },

            DomainValidationException validation => new ValidationProblemDetails(
                validation.Errors.ToDictionary(pair => pair.Key, pair => pair.Value))
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Érvénytelen adatok",
                Detail = validation.Message,
                Instance = httpContext.Request.Path
            },

            InvalidStatusTransitionException transition => CreateStatusTransitionProblemDetails(
                httpContext,
                transition),

            _ => new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Váratlan szerverhiba",
                Detail = "Váratlan hiba történt a kérés feldolgozása közben.",
                Instance = httpContext.Request.Path
            }
        };

    private static ProblemDetails CreateStatusTransitionProblemDetails(
        HttpContext httpContext,
        InvalidStatusTransitionException transition)
    {
        ProblemDetails details = new()
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Érvénytelen állapotváltás",
            Detail = transition.Message,
            Instance = httpContext.Request.Path
        };

        details.Extensions["currentStatus"] = transition.CurrentStatus.ToString();
        details.Extensions["attemptedStatus"] = transition.AttemptedStatus.ToString();

        return details;
    }
}
