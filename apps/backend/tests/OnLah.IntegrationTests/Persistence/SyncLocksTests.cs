using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnLah.Domain.BusStops;
using OnLah.Infrastructure.Persistence;
using OnLah.IntegrationTests.Common;
using Xunit;

namespace OnLah.IntegrationTests.Persistence;

public sealed class SyncLocksTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task RunUnderSyncLockAsync_LockIsFree_RunsTheWorkCommitsAndReturnsTrue()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OnLahDbContext>();
        await db.BusStops.ExecuteDeleteAsync();

        var ran = await db.RunUnderSyncLockAsync(SyncLocks.BusStops, async ct =>
        {
            await db.BusStops.AddAsync(BusStop.Create("20001", "Rd", "Committed", 1.3, 103.8), ct);
        });

        Assert.True(ran);
        using var check = factory.Services.CreateScope();
        Assert.Equal(1, await check.ServiceProvider.GetRequiredService<OnLahDbContext>().BusStops.CountAsync());
    }

    [Fact]
    public async Task RunUnderSyncLockAsync_AnotherTransactionHoldsTheLock_ReturnsFalseWithoutRunningTheWork()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OnLahDbContext>();
        var worked = false;
        await using var held = await SyncLockHolder.HoldAsync(factory, SyncLocks.BusStops);

        var ran = await db.RunUnderSyncLockAsync(SyncLocks.BusStops, _ =>
        {
            worked = true;
            return Task.CompletedTask;
        });

        Assert.False(ran);
        Assert.False(worked);
    }

    [Fact]
    public async Task RunUnderSyncLockAsync_WorkThrows_RollsBackRethrowsAndReleasesTheLock()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OnLahDbContext>();
        await db.BusStops.ExecuteDeleteAsync();
        await db.BusStops.AddAsync(BusStop.Create("20002", "Rd", "Kept", 1.3, 103.8));
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.RunUnderSyncLockAsync(SyncLocks.BusStops, async ct =>
        {
            await db.BusStops.ExecuteDeleteAsync(ct);
            throw new InvalidOperationException("boom");
        }));

        using var check = factory.Services.CreateScope();
        var checkDb = check.ServiceProvider.GetRequiredService<OnLahDbContext>();
        Assert.Equal(1, await checkDb.BusStops.CountAsync());
        Assert.True(await checkDb.RunUnderSyncLockAsync(SyncLocks.BusStops, _ => Task.CompletedTask));
    }

    [Fact]
    public async Task RunUnderSyncLockAsync_EntitiesTrackedBeforeTheAttempt_AreNotSavedWithIt()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OnLahDbContext>();
        await db.BusStops.ExecuteDeleteAsync();
        await db.BusStops.AddAsync(BusStop.Create("20003", "Rd", "Left over from an earlier attempt", 1.3, 103.8));

        await db.RunUnderSyncLockAsync(SyncLocks.BusStops, async ct =>
        {
            await db.BusStops.AddAsync(BusStop.Create("20004", "Rd", "This attempt", 1.3, 103.8), ct);
        });

        using var check = factory.Services.CreateScope();
        var saved = await check.ServiceProvider.GetRequiredService<OnLahDbContext>().BusStops.Select(s => s.BusStopCode).ToListAsync();
        Assert.Equal(["20004"], saved);
    }
}
