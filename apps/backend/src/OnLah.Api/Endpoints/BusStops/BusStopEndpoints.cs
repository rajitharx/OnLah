using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using OnLah.Api.Middleware;
using OnLah.Application.BusStops;

namespace OnLah.Api.Endpoints.BusStops;

internal static class BusStopEndpoints
{
    internal static RouteGroupBuilder MapBusStopEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("bus-stops/nearby", GetNearbyAsync).CachePrivate(CacheLifetimes.ReferenceData);
        group.MapGet("bus-stops/search", SearchAsync).CachePublic(CacheLifetimes.ReferenceData);
        group.MapPost("admin/bus-stops/sync", TriggerSyncAsync).AddEndpointFilter<AdminKeyFilter>();
        return group;
    }

    private static async Task<Results<Ok<IReadOnlyList<BusStopDto>>, ProblemHttpResult>> GetNearbyAsync(
        double lat,
        double lng,
        double radiusMeters,
        GetNearbyStopsService service,
        IValidator<GetNearbyStopsRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(new GetNearbyStopsRequest(lat, lng, radiusMeters), cancellationToken);
        if (!validation.IsValid)
            return Problems.Invalid(validation);

        var result = await service.GetNearbyAsync(lat, lng, radiusMeters, cancellationToken);

        if (result.IsFailure)
            return Problems.FromUseCase(result.Error);

        return TypedResults.Ok(result.Value!);
    }

    private static async Task<Results<Ok<IReadOnlyList<BusStopDto>>, ProblemHttpResult>> SearchAsync(
        string query,
        SearchBusStopsService service,
        IValidator<SearchBusStopsRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(new SearchBusStopsRequest(query), cancellationToken);
        if (!validation.IsValid)
            return Problems.Invalid(validation);

        var result = await service.SearchAsync(query, cancellationToken);

        if (result.IsFailure)
            return Problems.FromUseCase(result.Error);

        return TypedResults.Ok(result.Value!);
    }

    private static Task<Results<Ok<BusStopSyncResponse>, ProblemHttpResult>> TriggerSyncAsync(
        BusStopSyncService syncService,
        ILogger<BusStopSyncService> logger,
        CancellationToken cancellationToken) =>
        SyncProblem.RunAsync(() => syncService.SyncAsync(cancellationToken), count => new BusStopSyncResponse(count), logger, "Bus stop sync");
}

internal sealed record GetNearbyStopsRequest(double Lat, double Lng, double RadiusMeters);

internal sealed record BusStopSyncResponse(int StopsSynced);

internal sealed record SearchBusStopsRequest(string Query);

internal sealed class SearchBusStopsValidator : AbstractValidator<SearchBusStopsRequest>
{
    public SearchBusStopsValidator()
    {
        RuleFor(x => x.Query)
            .NotEmpty().WithMessage("Query is required.")
            .MinimumLength(2).WithMessage("Query must be at least 2 characters.")
            .MaximumLength(50).WithMessage("Query must be 50 characters or fewer.");
    }
}

internal sealed class GetNearbyStopsValidator : AbstractValidator<GetNearbyStopsRequest>
{
    public GetNearbyStopsValidator()
    {
        RuleFor(x => x.Lat).InclusiveBetween(-90, 90).WithMessage("Latitude must be between -90 and 90.");
        RuleFor(x => x.Lng).InclusiveBetween(-180, 180).WithMessage("Longitude must be between -180 and 180.");
        RuleFor(x => x.RadiusMeters).GreaterThan(0).LessThanOrEqualTo(5000)
            .WithMessage("Radius must be between 1 and 5000 metres.");
    }
}
