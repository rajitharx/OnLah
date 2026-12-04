using OnLah.Domain.BusStops;

namespace OnLah.Application.Common.Interfaces;

public interface ILtaBusStopClient
{
    IAsyncEnumerable<BusStop> GetAllStopsAsync(CancellationToken cancellationToken = default);
}
