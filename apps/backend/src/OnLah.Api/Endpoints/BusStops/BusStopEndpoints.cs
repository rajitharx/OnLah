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

    private static Task<Results<Ok<BusStopSyncResult>, ProblemHttpResult>> TriggerSyncAsync(
        BusStopSyncService syncService,
        ILogger<BusStopSyncService> logger,
        CancellationToken cancellationToken) =>
        SyncProblem.RunAsync(() => syncService.SyncAsync(cancellationToken), logger, "Bus stop sync");
}
