using OnLah.Application.BusArrivals;
using OnLah.Application.Common.Interfaces;
using OnLah.Domain.Common;

namespace OnLah.Infrastructure.Lta;

/// <summary>
/// Resolves the inner client again for every call. A singleton that held one typed HttpClient for the life of the
/// process would stop HttpClientFactory from ever rotating its handler, so DNS changes would never be picked up.
/// </summary>
internal sealed class PerCallLtaBusClient(Func<ILtaBusClient> resolve) : ILtaBusClient
{
    public Task<Result<IReadOnlyList<BusArrival>>> GetArrivalsAsync(
        string stopCode,
        CancellationToken cancellationToken = default) =>
        resolve().GetArrivalsAsync(stopCode, cancellationToken);
}
