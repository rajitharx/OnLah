using OnLah.Domain.Common;

namespace OnLah.Domain.BusStops;

public interface IBusStopRepository
{
    /// <summary>The stops inside the box. The box can be larger than the area wanted, so callers check distance themselves.</summary>
    Task<IReadOnlyList<BusStop>> GetWithinAsync(GeoBounds bounds, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BusStop>> SearchAsync(StopSearchQuery query, int maxResults, CancellationToken cancellationToken = default);
    /// <summary>
    /// Swaps the stored stops for <paramref name="stops"/>. Returns false, changing nothing, while another sync is writing.
    /// A collection, not a sequence, because a retried transaction reads the rows again.
    /// </summary>
    Task<bool> ReplaceAllAsync(IReadOnlyCollection<BusStop> stops, CancellationToken cancellationToken = default);
    Task<int> CountAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BusStop>> GetByCodesAsync(IEnumerable<string> busStopCodes, CancellationToken cancellationToken = default);
}
