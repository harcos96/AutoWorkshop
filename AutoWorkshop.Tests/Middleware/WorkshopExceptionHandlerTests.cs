using AutoWorkshop.Api.Domain.Entities;
using AutoWorkshop.Api.Domain.Exceptions;
using AutoWorkshop.Api.Middleware;
using AutoWorkshop.Contracts.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace AutoWorkshop.Tests.Middleware;

// Központi hibakezelő tesztek: 404, 400, 409, 499, 500 válaszok és naplózási szintek ellenőrzése
public sealed class WorkshopExceptionHandlerTests
{
    private readonly IProblemDetailsService _problemDetailsService = Substitute.For<IProblemDetailsService>();
    private readonly ILogger<WorkshopExceptionHandler> _logger = Substitute.For<ILogger<WorkshopExceptionHandler>>();

    public WorkshopExceptionHandlerTests()
    {
        _problemDetailsService
            .TryWriteAsync(Arg.Any<ProblemDetailsContext>())
            .Returns(ValueTask.FromResult(true));
    }

    private WorkshopExceptionHandler CreateSut() => new(_problemDetailsService, _logger);

    private static DefaultHttpContext CreateHttpContext(string method = "GET", string path = "/api/test")
    {
        DefaultHttpContext context = new();
        context.Request.Method = method;
        context.Request.Path = path;
        return context;
    }

    [Fact]
    public async Task EntityNotFoundException_TryHandleAsync_Writes404ProblemDetailsAndLogsWarning()
    {
        // Arrange
        DefaultHttpContext httpContext = CreateHttpContext("GET", "/api/customers/99");
        EntityNotFoundException exception = new("ügyfél", 99);
        ProblemDetailsContext? capturedContext = null;
        _problemDetailsService
            .TryWriteAsync(Arg.Do<ProblemDetailsContext>(ctx => capturedContext = ctx))
            .Returns(ValueTask.FromResult(true));
        WorkshopExceptionHandler sut = CreateSut();

        // Act
        bool handled = await sut.TryHandleAsync(httpContext, exception, CancellationToken.None);

        // Assert
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status404NotFound, httpContext.Response.StatusCode);
        Assert.NotNull(capturedContext);
        Assert.Equal(StatusCodes.Status404NotFound, capturedContext.ProblemDetails.Status);
        Assert.Equal("Az erőforrás nem található", capturedContext.ProblemDetails.Title);
        Assert.Equal(exception.Message, capturedContext.ProblemDetails.Detail);
        Assert.Equal("/api/customers/99", capturedContext.ProblemDetails.Instance);
        AssertLoggedLevel(LogLevel.Warning, expectedCount: 1);
        AssertLoggedLevel(LogLevel.Error, expectedCount: 0);
    }

    [Fact]
    public async Task DomainValidationException_TryHandleAsync_Writes400ValidationProblemDetailsAndLogsWarning()
    {
        // Arrange
        DefaultHttpContext httpContext = CreateHttpContext("POST", "/api/customers");
        Dictionary<string, string[]> errors = new(StringComparer.Ordinal)
        {
            [nameof(Customer.FullName)] = ["Az ügyfél nevének megadása kötelező."],
            [nameof(Customer.Email)] = ["Érvényes e-mail címet adjon meg (pl. nev@pelda.hu)."]
        };
        DomainValidationException exception = new(errors);
        ProblemDetailsContext? capturedContext = null;
        _problemDetailsService
            .TryWriteAsync(Arg.Do<ProblemDetailsContext>(ctx => capturedContext = ctx))
            .Returns(ValueTask.FromResult(true));
        WorkshopExceptionHandler sut = CreateSut();

        // Act
        bool handled = await sut.TryHandleAsync(httpContext, exception, CancellationToken.None);

        // Assert
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status400BadRequest, httpContext.Response.StatusCode);
        Assert.NotNull(capturedContext);
        ValidationProblemDetails validationDetails = Assert.IsType<ValidationProblemDetails>(capturedContext.ProblemDetails);
        Assert.Equal("Érvénytelen adatok", validationDetails.Title);
        Assert.Equal(exception.Message, validationDetails.Detail);
        Assert.Equal("/api/customers", validationDetails.Instance);
        Assert.Equal(errors[nameof(Customer.FullName)], validationDetails.Errors[nameof(Customer.FullName)]);
        Assert.Equal(errors[nameof(Customer.Email)], validationDetails.Errors[nameof(Customer.Email)]);
        AssertLoggedLevel(LogLevel.Warning, expectedCount: 1);
        AssertLoggedLevel(LogLevel.Error, expectedCount: 0);
    }

    [Fact]
    public async Task InvalidStatusTransitionException_TryHandleAsync_Writes400ValidationProblemDetailsWithExtensions()
    {
        // Arrange
        DefaultHttpContext httpContext = CreateHttpContext("PATCH", "/api/repair-jobs/5/status");
        InvalidStatusTransitionException exception = new(RepairStatus.Completed, RepairStatus.Registered);
        ProblemDetailsContext? capturedContext = null;
        _problemDetailsService
            .TryWriteAsync(Arg.Do<ProblemDetailsContext>(ctx => capturedContext = ctx))
            .Returns(ValueTask.FromResult(true));
        WorkshopExceptionHandler sut = CreateSut();

        // Act
        bool handled = await sut.TryHandleAsync(httpContext, exception, CancellationToken.None);

        // Assert
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status400BadRequest, httpContext.Response.StatusCode);
        Assert.NotNull(capturedContext);
        ValidationProblemDetails validationDetails = Assert.IsType<ValidationProblemDetails>(capturedContext.ProblemDetails);
        Assert.Equal("Érvénytelen állapotváltás", validationDetails.Title);
        Assert.Equal(exception.Message, validationDetails.Detail);
        Assert.Equal([exception.Message], validationDetails.Errors[nameof(RepairJob.Status)]);
        Assert.Equal(nameof(RepairStatus.Completed), validationDetails.Extensions["currentStatus"]);
        Assert.Equal(nameof(RepairStatus.Registered), validationDetails.Extensions["attemptedStatus"]);
        AssertLoggedLevel(LogLevel.Warning, expectedCount: 1);
        AssertLoggedLevel(LogLevel.Error, expectedCount: 0);
    }

    [Fact]
    public async Task DbUpdateConcurrencyException_TryHandleAsync_Writes409ConflictProblemDetailsAndLogsWarning()
    {
        // Arrange
        DefaultHttpContext httpContext = CreateHttpContext("PUT", "/api/customers/4");
        DbUpdateConcurrencyException exception = new("Concurrent modification detected.");
        ProblemDetailsContext? capturedContext = null;
        _problemDetailsService
            .TryWriteAsync(Arg.Do<ProblemDetailsContext>(ctx => capturedContext = ctx))
            .Returns(ValueTask.FromResult(true));
        WorkshopExceptionHandler sut = CreateSut();

        // Act
        bool handled = await sut.TryHandleAsync(httpContext, exception, CancellationToken.None);

        // Assert
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status409Conflict, httpContext.Response.StatusCode);
        Assert.NotNull(capturedContext);
        Assert.Equal(StatusCodes.Status409Conflict, capturedContext.ProblemDetails.Status);
        Assert.Equal("Adatütközés", capturedContext.ProblemDetails.Title);
        Assert.DoesNotContain("Concurrent modification", capturedContext.ProblemDetails.Detail);
        AssertLoggedLevel(LogLevel.Warning, expectedCount: 1);
        AssertLoggedLevel(LogLevel.Error, expectedCount: 0);
    }

    [Fact]
    public async Task SqliteConstraintDbUpdateException_TryHandleAsync_Writes409ConflictProblemDetails()
    {
        // Arrange
        DefaultHttpContext httpContext = CreateHttpContext("POST", "/api/repair-jobs");
        SqliteException sqliteException = new("FOREIGN KEY constraint failed", 19);
        DbUpdateException exception = new("Save failed", sqliteException);
        ProblemDetailsContext? capturedContext = null;
        _problemDetailsService
            .TryWriteAsync(Arg.Do<ProblemDetailsContext>(ctx => capturedContext = ctx))
            .Returns(ValueTask.FromResult(true));
        WorkshopExceptionHandler sut = CreateSut();

        // Act
        bool handled = await sut.TryHandleAsync(httpContext, exception, CancellationToken.None);

        // Assert
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status409Conflict, httpContext.Response.StatusCode);
        Assert.NotNull(capturedContext);
        Assert.Equal(StatusCodes.Status409Conflict, capturedContext.ProblemDetails.Status);
        Assert.Equal("Adatütközés", capturedContext.ProblemDetails.Title);
        AssertLoggedLevel(LogLevel.Warning, expectedCount: 1);
        AssertLoggedLevel(LogLevel.Error, expectedCount: 0);
    }

    [Fact]
    public async Task NonConstraintDbUpdateException_TryHandleAsync_Writes500RedactedProblemDetailsAndLogsError()
    {
        // Arrange
        DefaultHttpContext httpContext = CreateHttpContext("POST", "/api/repair-jobs");
        SqliteException sqliteException = new("database is locked", 5);
        DbUpdateException exception = new("Save failed", sqliteException);
        ProblemDetailsContext? capturedContext = null;
        _problemDetailsService
            .TryWriteAsync(Arg.Do<ProblemDetailsContext>(ctx => capturedContext = ctx))
            .Returns(ValueTask.FromResult(true));
        WorkshopExceptionHandler sut = CreateSut();

        // Act
        bool handled = await sut.TryHandleAsync(httpContext, exception, CancellationToken.None);

        // Assert
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, httpContext.Response.StatusCode);
        Assert.NotNull(capturedContext);
        Assert.Equal("Váratlan szerverhiba", capturedContext.ProblemDetails.Title);
        Assert.DoesNotContain("locked", capturedContext.ProblemDetails.Detail);
        AssertLoggedLevel(LogLevel.Error, expectedCount: 1);
        AssertLoggedLevel(LogLevel.Warning, expectedCount: 0);
    }

    [Fact]
    public async Task ClientAbortedOperationCanceledException_TryHandleAsync_Sets499LogsInformationAndSkipsProblemDetails()
    {
        // Arrange
        using CancellationTokenSource cts = new();
        cts.Cancel();
        DefaultHttpContext httpContext = CreateHttpContext("GET", "/api/repair-jobs");
        httpContext.RequestAborted = cts.Token;
        OperationCanceledException exception = new(cts.Token);
        WorkshopExceptionHandler sut = CreateSut();

        // Act
        bool handled = await sut.TryHandleAsync(httpContext, exception, cts.Token);

        // Assert
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status499ClientClosedRequest, httpContext.Response.StatusCode);
        await _problemDetailsService.DidNotReceive().TryWriteAsync(Arg.Any<ProblemDetailsContext>());
        AssertLoggedLevel(LogLevel.Information, expectedCount: 1);
        AssertLoggedLevel(LogLevel.Error, expectedCount: 0);
        AssertLoggedLevel(LogLevel.Warning, expectedCount: 0);
    }

    [Fact]
    public async Task UnabortedOperationCanceledException_TryHandleAsync_Writes500AndLogsError()
    {
        // Arrange
        DefaultHttpContext httpContext = CreateHttpContext("GET", "/api/repair-jobs");
        OperationCanceledException exception = new("Internal timeout");
        ProblemDetailsContext? capturedContext = null;
        _problemDetailsService
            .TryWriteAsync(Arg.Do<ProblemDetailsContext>(ctx => capturedContext = ctx))
            .Returns(ValueTask.FromResult(true));
        WorkshopExceptionHandler sut = CreateSut();

        // Act
        bool handled = await sut.TryHandleAsync(httpContext, exception, CancellationToken.None);

        // Assert
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, httpContext.Response.StatusCode);
        Assert.NotNull(capturedContext);
        Assert.DoesNotContain("Internal timeout", capturedContext.ProblemDetails.Detail);
        AssertLoggedLevel(LogLevel.Error, expectedCount: 1);
    }

    [Fact]
    public async Task UnhandledGenericException_TryHandleAsync_Writes500WithRedactedMessageAndLogsError()
    {
        // Arrange
        DefaultHttpContext httpContext = CreateHttpContext("DELETE", "/api/customers/1");
        InvalidOperationException exception = new("Sensitive internal connection string details");
        ProblemDetailsContext? capturedContext = null;
        _problemDetailsService
            .TryWriteAsync(Arg.Do<ProblemDetailsContext>(ctx => capturedContext = ctx))
            .Returns(ValueTask.FromResult(true));
        WorkshopExceptionHandler sut = CreateSut();

        // Act
        bool handled = await sut.TryHandleAsync(httpContext, exception, CancellationToken.None);

        // Assert
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, httpContext.Response.StatusCode);
        Assert.NotNull(capturedContext);
        Assert.Equal(StatusCodes.Status500InternalServerError, capturedContext.ProblemDetails.Status);
        Assert.Equal("Váratlan szerverhiba", capturedContext.ProblemDetails.Title);
        Assert.Equal("Váratlan hiba történt a kérés feldolgozása közben.", capturedContext.ProblemDetails.Detail);
        Assert.DoesNotContain("Sensitive", capturedContext.ProblemDetails.Detail);
        AssertLoggedLevel(LogLevel.Error, expectedCount: 1);
        AssertLoggedLevel(LogLevel.Warning, expectedCount: 0);
    }

    private void AssertLoggedLevel(LogLevel level, int expectedCount)
    {
        int actualCount = _logger.ReceivedCalls().Count(call =>
            call.GetMethodInfo().Name == nameof(ILogger.Log) &&
            call.GetArguments().Length > 0 &&
            call.GetArguments()[0] is LogLevel argLevel &&
            argLevel == level);

        Assert.Equal(expectedCount, actualCount);
    }
}
