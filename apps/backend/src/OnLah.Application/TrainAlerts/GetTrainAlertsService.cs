using OnLah.Application.Common.Interfaces;
using OnLah.Domain.Common;

namespace OnLah.Application.TrainAlerts;

public sealed class GetTrainAlertsService(ILtaTrainAlertClient ltaClient)
{
    public Task<Result<TrainAlertsResult>> GetAsync(CancellationToken cancellationToken = default) =>
        ltaClient.GetAlertsAsync(cancellationToken);
}
