using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using OnLah.Api.Middleware;
using OnLah.Application.BusArrivals;
using OnLah.Application.Common.Interfaces;

namespace OnLah.Api.Endpoints.BusArrivals;

internal static class BusArrivalEndpoints
{
    internal static RouteGroupBuilder MapBusArrivalEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("bus-arrivals", GetArrivalsAsync).NoStore();
        return group;
    }

    private static async Task<Results<Ok<BusArrivalsResponse>, ProblemHttpResult>> GetArrivalsAsync(
        string stopCode,
        GetBusArrivalsService service,
        IClock clock,
        IValidator<GetBusArrivalsRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(new GetBusArrivalsRequest(stopCode), cancellationToken);
        if (!validation.IsValid)
            return Problems.Invalid(validation);

        var result = await service.GetAsync(stopCode, cancellationToken);

        if (result.IsFailure)
            return Problems.FromUseCase(result.Error);

        return TypedResults.Ok(new BusArrivalsResponse(stopCode, clock.UtcNow, result.Value!));
    }
}

internal sealed record GetBusArrivalsRequest(string StopCode);

internal sealed record BusArrivalsResponse(
    string StopCode,
    DateTimeOffset FetchedAt,
    IReadOnlyList<BusArrival> Services);

internal sealed class GetBusArrivalsValidator : AbstractValidator<GetBusArrivalsRequest>
{
    public GetBusArrivalsValidator()
    {
        RuleFor(x => x.StopCode)
            .NotEmpty()
            .Length(5)
            .MatchStopCodeFormat("StopCode");
    }
}
