using Microsoft.AspNetCore.Http.HttpResults;
using OnLah.Domain.Common;

namespace OnLah.Api.Endpoints;

internal static class SyncProblem
{
    private const string UnavailableDetail = "LTA sent an empty or truncated dataset. Stored data was kept.";

    internal static ProblemHttpResult From(DomainError error) => error.Kind switch
    {
        ErrorKind.Conflict => TypedResults.Problem(detail: error.Description, statusCode: StatusCodes.Status409Conflict),
        ErrorKind.Unavailable => TypedResults.Problem(detail: UnavailableDetail, statusCode: StatusCodes.Status502BadGateway),
        _ => TypedResults.Problem(detail: error.Description, statusCode: StatusCodes.Status500InternalServerError),
    };
}
