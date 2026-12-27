using Microsoft.Extensions.Logging;
using OnLah.Application.Common;
using OnLah.Application.Common.Interfaces;
using OnLah.Domain.BusStops;
using OnLah.Domain.Common;

namespace OnLah.Application.BusStops;

public sealed record BusStopSyncResult(int StopsSynced);

public sealed partial class BusStopSyncService(ILtaBusStopClient ltaClient, IBusStopRepository repository, ILogger<BusStopSyncService> logger)
{
    private const string Resource = "BusStopSync";

    public async Task<Result<BusStopSyncResult>> SyncAsync(CancellationToken cancellationToken = default)
    {
        LogSyncStarted();
        var stops = await ltaClient.GetAllStopsAsync(cancellationToken).ToListAsync(cancellationToken);

        var size = new ReplacementSize(stops.Count, await repository.CountAsync(cancellationToken));
        if (!size.IsPlausible)
        {
            LogImplausibleReply(size.Fetched, size.Stored);
            return DomainError.Unavailable(Resource);
        }

        if (!await repository.ReplaceAllAsync(stops, cancellationToken))
            return DomainError.Conflict(Resource, "A bus stop sync is already running.");

        LogSyncComplete(stops.Count);
        return new BusStopSyncResult(stops.Count);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Bus stop sync started")]
    private partial void LogSyncStarted();

    [LoggerMessage(Level = LogLevel.Warning, Message = "Bus stop sync refused: LTA sent {Fetched} stops against {Stored} stored")]
    private partial void LogImplausibleReply(int fetched, int stored);

    [LoggerMessage(Level = LogLevel.Information, Message = "Bus stop sync complete — {Count} stops loaded")]
    private partial void LogSyncComplete(int count);
}
