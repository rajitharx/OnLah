using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using OnLah.Api.Middleware;
using OnLah.Application.RouteTracker;

namespace OnLah.Api.Endpoints.RouteTracker;

internal static class RouteTrackerEndpoints
{
    internal static RouteGroupBuilder MapRouteTrackerEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("route-tracker", GetAsync).NoStore();
        return group;
    }

    private static async Task<Results<Ok<RouteTrackerDto>, ProblemHttpResult>> GetAsync(
        string busStopCode,
        string serviceNo,
        int? direction,
        string? destinationCode,
        RouteTrackerService service,
        IValidator<GetRouteTrackerRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(new GetRouteTrackerRequest(busStopCode, serviceNo, direction, destinationCode), cancellationToken);
        if (!validation.IsValid)
            return Problems.Invalid(validation);

        var result = await service.GetAsync(busStopCode, serviceNo, direction, destinationCode, cancellationToken);
        if (result.IsFailure)
            return Problems.FromUseCase(result.Error);

        return TypedResults.Ok(result.Value!);
    }
}
