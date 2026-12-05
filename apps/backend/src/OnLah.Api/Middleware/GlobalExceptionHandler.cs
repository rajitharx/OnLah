using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace OnLah.Api.Middleware;

internal sealed partial class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var correlationId = context.TraceIdentifier;

        LogUnhandledException(exception, correlationId);

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "An unexpected error occurred.",
            Extensions = { ["correlationId"] = correlationId },
        };

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        if (await problemDetails.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem }))
            return true;

        // No writer accepted the request, for example when Accept lists only types the writers cannot serve. The
        // caller still gets the problem as JSON rather than an empty 500.
        await context.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception. CorrelationId: {CorrelationId}")]
    private partial void LogUnhandledException(Exception exception, string correlationId);
}
