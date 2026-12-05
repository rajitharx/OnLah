using Microsoft.EntityFrameworkCore;
using OnLah.Domain.BusNetwork;

namespace OnLah.Infrastructure.Persistence.Repositories;

internal sealed class BusNetworkRepository(OnLahDbContext context) : IBusNetworkRepository
{
    public async Task<IReadOnlyList<BusService>> GetServicesAsync(string serviceNo, CancellationToken cancellationToken = default) =>
        await context.BusServices.AsNoTracking()
            .Where(s => s.ServiceNo == serviceNo)
            .OrderBy(s => s.Direction)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<BusRoute>> GetRoutesAsync(string serviceNo, CancellationToken cancellationToken = default) =>
        await context.BusRoutes.AsNoTracking()
            .Where(r => r.ServiceNo == serviceNo)
            .OrderBy(r => r.Direction)
            .ThenBy(r => r.StopSequence)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<BusRoute>> GetRoutesForStopAsync(string stopCode, CancellationToken cancellationToken = default) =>
        await context.BusRoutes.AsNoTracking()
            .Where(r => r.BusStopCode == stopCode)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<BusService>> GetServicesForStopAsync(string stopCode, CancellationToken cancellationToken = default) =>
        await context.BusServices.AsNoTracking()
            .Where(s => context.BusRoutes.Any(r =>
                r.BusStopCode == stopCode && r.ServiceNo == s.ServiceNo && r.Direction == s.Direction))
            .OrderBy(s => s.ServiceNo)
            .ThenBy(s => s.Direction)
            .ToListAsync(cancellationToken);

    public async Task<(int Services, int Routes)> CountAsync(CancellationToken cancellationToken = default) =>
        (await context.BusServices.CountAsync(cancellationToken), await context.BusRoutes.CountAsync(cancellationToken));

    public Task<bool> ReplaceAllAsync(IReadOnlyCollection<BusService> services, IReadOnlyCollection<BusRoute> routes, CancellationToken cancellationToken = default) =>
        context.RunUnderSyncLockAsync(SyncLocks.BusNetwork, async ct =>
        {
            await context.BusRoutes.ExecuteDeleteAsync(ct);
            await context.BusServices.ExecuteDeleteAsync(ct);
            await context.BusServices.AddRangeAsync(services, ct);
            await context.BusRoutes.AddRangeAsync(routes, ct);
        }, cancellationToken);
}
