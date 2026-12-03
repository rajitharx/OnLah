using OnLah.Application.Common;
using OnLah.Application.Common.Interfaces;
using OnLah.Domain.Common;

namespace OnLah.Application.BusArrivals;

public sealed class CachedBusArrivalClient(ILtaBusClient inner, IClock clock, TimeSpan timeToLive) : ILtaBusClient
{
    private readonly SingleFlightCache<string, IReadOnlyList<BusArrival>> _cache = new(clock, timeToLive);

    public Task<Result<IReadOnlyList<BusArrival>>> GetArrivalsAsync(
        string stopCode,
        CancellationToken cancellationToken = default) =>
        _cache.GetAsync(stopCode, () => inner.GetArrivalsAsync(stopCode), cancellationToken);
}
