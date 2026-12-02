using OnLah.Application.Common.Interfaces;
using OnLah.Application.TrainAlerts;
using OnLah.Domain.Common;

namespace OnLah.Infrastructure.Lta;

/// <summary>See <see cref="PerCallLtaBusClient"/>: the typed HttpClient is resolved again for every call.</summary>
internal sealed class PerCallLtaTrainAlertClient(Func<ILtaTrainAlertClient> resolve) : ILtaTrainAlertClient
{
    public Task<Result<TrainAlertsResult>> GetAlertsAsync(CancellationToken cancellationToken = default) =>
        resolve().GetAlertsAsync(cancellationToken);
}
