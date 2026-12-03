using FluentValidation.Results;
using Microsoft.AspNetCore.Http.HttpResults;
using OnLah.Domain.Common;

namespace OnLah.Api.Endpoints;

/// <summary>
/// The RFC 9457 problem responses every endpoint returns for a failed validation or a failed use case. The admin sync
/// endpoints map errors differently (a conflict is a 409, an empty dataset a 502) and use <see cref="SyncProblem"/>.
/// </summary>
internal static class Problems
{
    internal static ProblemHttpResult Invalid(ValidationResult validation) =>
        TypedResults.Problem(
            detail: string.Join("; ", validation.Errors.Select(e => e.ErrorMessage)),
            statusCode: StatusCodes.Status422UnprocessableEntity);

    internal static ProblemHttpResult FromUseCase(DomainError error) =>
        TypedResults.Problem(detail: error.Description, statusCode: StatusFor(error.Kind));

    private static int StatusFor(ErrorKind kind) => kind switch
    {
        ErrorKind.NotFound => StatusCodes.Status404NotFound,
        ErrorKind.Unavailable => StatusCodes.Status502BadGateway,
        _ => StatusCodes.Status500InternalServerError,
    };
}
