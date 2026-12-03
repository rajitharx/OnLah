using OnLah.Application.Common;
using OnLah.Application.Common.Interfaces;
using OnLah.Domain.Common;

namespace OnLah.Application.TrainAlerts;

public sealed class CachedTrainAlertClient(ILtaTrainAlertClient inner, IClock clock, TimeSpan timeToLive) : ILtaTrainAlertClient
{
    private const string AlertsKey = "train-alerts";

    private readonly SingleFlightCache<string, TrainAlertsResult> _cache = new(clock, timeToLive);

    public Task<Result<TrainAlertsResult>> GetAlertsAsync(CancellationToken cancellationToken = default) =>
        _cache.GetAsync(AlertsKey, () => inner.GetAlertsAsync(), cancellationToken);
}
