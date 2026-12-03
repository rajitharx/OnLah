using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using OnLah.Api.Middleware;
using OnLah.Application.BusServices;

namespace OnLah.Api.Endpoints.BusServices;

internal static class BusServiceEndpoints
{
    internal static RouteGroupBuilder MapBusServiceEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("bus-services/{serviceNo}", GetDetailsAsync).CachePublic(CacheLifetimes.ReferenceData);
        group.MapPost("admin/bus-network/sync", SyncAsync).AddEndpointFilter<AdminKeyFilter>();
        return group;
    }

    private static async Task<Results<Ok<BusServiceDetailsDto>, ProblemHttpResult>> GetDetailsAsync(
        string serviceNo,
        GetBusServiceDetailsService service,
        IValidator<GetBusServiceRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(new GetBusServiceRequest(serviceNo), cancellationToken);
        if (!validation.IsValid)
            return Problems.Invalid(validation);

        var result = await service.GetAsync(serviceNo, cancellationToken);
        if (result.IsFailure)
            return Problems.FromUseCase(result.Error);

        return TypedResults.Ok(result.Value!);
    }

    private static Task<Results<Ok<BusNetworkSyncResult>, ProblemHttpResult>> SyncAsync(
        BusNetworkSyncService syncService,
        ILogger<BusNetworkSyncService> logger,
        CancellationToken cancellationToken) =>
        SyncProblem.RunAsync(() => syncService.SyncAsync(cancellationToken), result => result, logger, "Bus network sync");
}

internal sealed record GetBusServiceRequest(string ServiceNo);

internal sealed class GetBusServiceValidator : AbstractValidator<GetBusServiceRequest>
{
    public GetBusServiceValidator()
    {
        RuleFor(x => x.ServiceNo)
            .BeServiceNumber();
    }
}
