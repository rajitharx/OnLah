using OnLah.Domain.BusStops;
using OnLah.Domain.Common;

namespace OnLah.Application.BusStops;

public sealed class SearchBusStopsService(IBusStopRepository repository)
{
    private const int MaxResults = 20;

    public async Task<Result<IReadOnlyList<BusStopDto>>> SearchAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        var stops = await repository.SearchAsync(StopSearchParser.Parse(query), MaxResults, cancellationToken);

        var results = stops
            .Select(s => new BusStopDto(s.BusStopCode, s.RoadName, s.Description, s.Latitude, s.Longitude, 0))
            .ToList();

        return results;
    }
}
