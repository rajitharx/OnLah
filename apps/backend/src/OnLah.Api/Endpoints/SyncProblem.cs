using Microsoft.AspNetCore.Http.HttpResults;
using OnLah.Domain.Common;

namespace OnLah.Api.Endpoints;

internal static partial class SyncProblem
{
    private const string UnavailableDetail = "LTA sent an empty or truncated dataset. Stored data was kept.";

    /// <summary>
    /// Runs an admin sync and turns every way it can end into a response: the mapped result, the problem for a failed
    /// result, or a 502 for an unexpected exception (logged here, never shown). Cancellation passes through.
    /// </summary>
    internal static async Task<Results<Ok<TResponse>, ProblemHttpResult>> RunAsync<T, TResponse>(
        Func<Task<Result<T>>> sync,
        Func<T, TResponse> toResponse,
        ILogger logger,
        string syncName)
    {
        try
        {
            var result = await sync();
            return result.IsSuccess ? TypedResults.Ok(toResponse(result.Value!)) : From(result.Error);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogSyncFailed(logger, ex, syncName);
            return TypedResults.Problem(
                detail: $"{syncName} failed. Check server logs for details.",
                statusCode: StatusCodes.Status502BadGateway);
        }
    }

    internal static ProblemHttpResult From(DomainError error) => error.Kind switch
    {
        ErrorKind.Conflict => TypedResults.Problem(detail: error.Description, statusCode: StatusCodes.Status409Conflict),
        ErrorKind.Unavailable => TypedResults.Problem(detail: UnavailableDetail, statusCode: StatusCodes.Status502BadGateway),
        _ => TypedResults.Problem(detail: error.Description, statusCode: StatusCodes.Status500InternalServerError),
    };

    [LoggerMessage(Level = LogLevel.Error, Message = "{SyncName} failed")]
    private static partial void LogSyncFailed(ILogger logger, Exception exception, string syncName);
}
