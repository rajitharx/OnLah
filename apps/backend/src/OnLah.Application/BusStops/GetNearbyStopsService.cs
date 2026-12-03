using OnLah.Domain.BusStops;
using OnLah.Domain.Common;

namespace OnLah.Application.BusStops;

public sealed class GetNearbyStopsService
{
    private readonly IBusStopRepository _repository;

    public GetNearbyStopsService(IBusStopRepository repository) =>
        _repository = repository;

    public async Task<Result<IReadOnlyList<BusStopDto>>> GetNearbyAsync(
        double latitude,
        double longitude,
        double radiusMeters,
        CancellationToken cancellationToken = default)
    {
        var user = new GeoPoint(latitude, longitude);
        var bounds = GeoBounds.Around(user, radiusMeters);
        var candidates = await _repository.GetWithinAsync(bounds, cancellationToken);

        var nearby = candidates
            .Select(s => (Stop: s, Distance: user.DistanceMetersTo(new GeoPoint(s.Latitude, s.Longitude))))
            .Where(x => x.Distance <= radiusMeters)
            .OrderBy(x => x.Distance)
            .Select(x => new BusStopDto(
                x.Stop.BusStopCode,
                x.Stop.RoadName,
                x.Stop.Description,
                x.Stop.Latitude,
                x.Stop.Longitude,
                Math.Round(x.Distance, 1)))
            .ToList();

        return nearby;
    }
}
