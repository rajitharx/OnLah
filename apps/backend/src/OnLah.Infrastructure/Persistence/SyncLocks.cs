using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace OnLah.Infrastructure.Persistence;

// Postgres advisory lock keys, one per dataset, so a stop sync and a network sync can still run side by side.
// A transaction-scoped lock is released on commit or rollback, so a crashed sync never leaves it held.
// RunUnderSyncLockAsync is the scaffold every sync's writes go through.
internal static class SyncLocks
{
    internal const long BusStops = 0x4F4E4C41_00000001;
    internal const long BusNetwork = 0x4F4E4C41_00000002;

    /// <summary>
    /// Runs a sync's writes in one transaction under the dataset's lock, retried as a whole by the execution strategy.
    /// Returns false, having written nothing, when another sync holds the lock. A throw rolls everything back.
    /// </summary>
    internal static Task<bool> RunUnderSyncLockAsync(
        this DbContext context,
        long lockKey,
        Func<CancellationToken, Task> work,
        CancellationToken cancellationToken = default) =>
        context.Database.CreateExecutionStrategy().ExecuteAsync(async ct =>
        {
            // A retry reruns this delegate on the same context, so drop what an earlier attempt left tracked.
            context.ChangeTracker.Clear();
            await using var transaction = await context.Database.BeginTransactionAsync(ct);
            if (!await context.Database.TryAcquireForTransactionAsync(lockKey, ct))
                return false;

            await work(ct);
            await context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return true;
        }, cancellationToken);

    internal static async Task<bool> TryAcquireForTransactionAsync(this DatabaseFacade database, long key, CancellationToken cancellationToken) =>
        await database.SqlQuery<bool>($"SELECT pg_try_advisory_xact_lock({key}) AS \"Value\"")
            .SingleAsync(cancellationToken);
}
