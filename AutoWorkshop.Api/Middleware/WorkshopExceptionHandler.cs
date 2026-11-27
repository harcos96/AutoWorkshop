using AutoWorkshop.Api.Domain.Entities;
using AutoWorkshop.Api.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Api.Middleware;

/// <summary>
/// Centralized exception handler converting domain, concurrency, and unhandled exceptions into
/// RFC 7807 <see cref="ProblemDetails"/> / <see cref="ValidationProblemDetails"/> responses.
/// </summary>
public sealed class WorkshopExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<WorkshopExceptionHandler> logger) : IExceptionHandler
{
    private const int SqliteConstraintErrorCode = 19;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation(
                "Request {Method} {Path} was canceled by the client.",
                httpContext.Request.Method,
                httpContext.Request.Path);

            httpContext.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            return true;
        }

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

            DbUpdateConcurrencyException => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Adatütközés",
                Detail = "A módosítani kívánt adat időközben megváltozott vagy törlődött. Kérjük, frissítse az oldalt, és próbálja újra.",
                Instance = httpContext.Request.Path
            },

            DbUpdateException dbUpdate when IsConstraintConflict(dbUpdate) => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Adatütközés",
                Detail = "A művelet adatbázis-ütközés miatt nem hajtható végre. Ellenőrizze a hivatkozott adatokat, és próbálja újra.",
                Instance = httpContext.Request.Path
            },

            _ => new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Váratlan szerverhiba",
                Detail = "Váratlan hiba történt a kérés feldolgozása közben.",
                Instance = httpContext.Request.Path
            }
        };

    private static bool IsConstraintConflict(DbUpdateException exception) =>
        exception.InnerException is SqliteException { SqliteErrorCode: SqliteConstraintErrorCode };

    private static ValidationProblemDetails CreateStatusTransitionProblemDetails(
        HttpContext httpContext,
        InvalidStatusTransitionException transition)
    {
        ValidationProblemDetails details = new(
            new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                [nameof(RepairJob.Status)] = [transition.Message]
            })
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
