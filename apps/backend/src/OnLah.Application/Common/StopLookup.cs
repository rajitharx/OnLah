using OnLah.Domain.BusStops;

namespace OnLah.Application.Common;

internal static class StopLookup
{
    /// <summary>The stops for these codes, by code. A code with no stop in the table is simply absent.</summary>
    internal static async Task<IReadOnlyDictionary<string, BusStop>> ByCodeAsync(
        this IBusStopRepository stops,
        IEnumerable<string> codes,
        CancellationToken cancellationToken)
    {
        var found = await stops.GetByCodesAsync(codes.Distinct().ToList(), cancellationToken);
        return found.ToDictionary(s => s.BusStopCode);
    }
}
