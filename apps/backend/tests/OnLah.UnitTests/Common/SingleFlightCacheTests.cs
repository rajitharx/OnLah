using OnLah.Application.Common;
using OnLah.Domain.Common;
using Xunit;

namespace OnLah.UnitTests.Common;

public sealed class SingleFlightCacheTests
{
    private static readonly TimeSpan Ttl = TimeSpan.FromSeconds(15);

    private readonly FakeClock _clock = new();
    private readonly SingleFlightCache<string, int> _sut;

    public SingleFlightCacheTests() => _sut = new SingleFlightCache<string, int>(_clock, Ttl);

    [Fact]
    public async Task GetAsync_SecondCallWithinTimeToLive_ServesTheCachedValueWithoutFetching()
    {
        var fetches = 0;
        Task<Result<int>> Fetch() => Task.FromResult(Result.Success(++fetches));

        await _sut.GetAsync("a", Fetch, CancellationToken.None);
        _clock.UtcNow = _clock.UtcNow.AddSeconds(14);
        var second = await _sut.GetAsync("a", Fetch, CancellationToken.None);

        Assert.Equal(1, second.Value);
        Assert.Equal(1, fetches);
    }

    [Fact]
    public async Task GetAsync_CallAfterTimeToLive_FetchesAgain()
    {
        var fetches = 0;
        Task<Result<int>> Fetch() => Task.FromResult(Result.Success(++fetches));

        await _sut.GetAsync("a", Fetch, CancellationToken.None);
        _clock.UtcNow = _clock.UtcNow.AddSeconds(16);
        var second = await _sut.GetAsync("a", Fetch, CancellationToken.None);

        Assert.Equal(2, second.Value);
    }

    [Fact]
    public async Task GetAsync_DifferentKeys_AreCachedSeparately()
    {
        var fetches = 0;
        Task<Result<int>> Fetch() => Task.FromResult(Result.Success(++fetches));

        var a = await _sut.GetAsync("a", Fetch, CancellationToken.None);
        var b = await _sut.GetAsync("b", Fetch, CancellationToken.None);

        Assert.Equal(1, a.Value);
        Assert.Equal(2, b.Value);
    }

    [Fact]
    public async Task GetAsync_ConcurrentCallsForOneKey_ShareASingleFetch()
    {
        var release = new TaskCompletionSource<Result<int>>();
        var fetches = 0;
        Task<Result<int>> Fetch()
        {
            Interlocked.Increment(ref fetches);
            return release.Task;
        }

        var first = _sut.GetAsync("a", Fetch, CancellationToken.None);
        var second = _sut.GetAsync("a", Fetch, CancellationToken.None);
        release.SetResult(Result.Success(7));

        Assert.Equal(7, (await first).Value);
        Assert.Equal(7, (await second).Value);
        Assert.Equal(1, fetches);
    }

    [Fact]
    public async Task GetAsync_FailedResult_IsNotCached()
    {
        var calls = 0;
        Task<Result<int>> Fetch() => Task.FromResult(++calls == 1
            ? Result.Failure<int>(DomainError.Unavailable("Lta"))
            : Result.Success(5));

        var failed = await _sut.GetAsync("a", Fetch, CancellationToken.None);
        var retried = await _sut.GetAsync("a", Fetch, CancellationToken.None);

        Assert.True(failed.IsFailure);
        Assert.Equal(5, retried.Value);
    }

    [Fact]
    public async Task GetAsync_FetchThrows_RethrowsAndDoesNotCacheTheFault()
    {
        var calls = 0;
        Task<Result<int>> Fetch() => ++calls == 1
            ? Task.FromException<Result<int>>(new InvalidOperationException("boom"))
            : Task.FromResult(Result.Success(5));

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.GetAsync("a", Fetch, CancellationToken.None));
        var retried = await _sut.GetAsync("a", Fetch, CancellationToken.None);

        Assert.Equal(5, retried.Value);
    }

    [Fact]
    public async Task GetAsync_FetchThrowsBeforeReturningATask_RethrowsAndDoesNotCacheTheFault()
    {
        var calls = 0;
        Task<Result<int>> Fetch() => ++calls == 1
            ? throw new InvalidOperationException("boom")
            : Task.FromResult(Result.Success(5));

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.GetAsync("a", Fetch, CancellationToken.None));
        var retried = await _sut.GetAsync("a", Fetch, CancellationToken.None);

        Assert.Equal(5, retried.Value);
    }

    [Fact]
    public async Task GetAsync_CallerCancels_StopsWaitingButTheSharedFetchStillServesOthers()
    {
        var release = new TaskCompletionSource<Result<int>>();
        var fetches = 0;
        Task<Result<int>> Fetch()
        {
            Interlocked.Increment(ref fetches);
            return release.Task;
        }
        using var cts = new CancellationTokenSource();

        var cancelled = _sut.GetAsync("a", Fetch, cts.Token);
        var patient = _sut.GetAsync("a", Fetch, CancellationToken.None);
        await cts.CancelAsync();
        release.SetResult(Result.Success(9));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
        Assert.Equal(9, (await patient).Value);
        Assert.Equal(1, fetches);
    }

    [Fact]
    public async Task GetAsync_FetchBlocksSynchronously_DoesNotHoldUpACallForAnotherKey()
    {
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        Task<Result<int>> Blocking()
        {
            started.Set();
            release.Wait(TimeSpan.FromSeconds(30));
            return Task.FromResult(Result.Success(1));
        }

        var slow = Task.Run(() => _sut.GetAsync("slow", Blocking, CancellationToken.None));
        try
        {
            Assert.True(started.Wait(TimeSpan.FromSeconds(10)));

            var other = _sut.GetAsync("other", () => Task.FromResult(Result.Success(2)), CancellationToken.None);
            var finished = await Task.WhenAny(other, Task.Delay(TimeSpan.FromSeconds(10)));

            Assert.Same(other, finished);
        }
        finally
        {
            release.Set();
        }

        await slow;
    }

    [Fact]
    public async Task GetAsync_EveryCallerCancelsThenTheFetchFails_TheFailureIsNotKept()
    {
        var release = new TaskCompletionSource<Result<int>>();
        var calls = 0;
        Task<Result<int>> Fetch() => ++calls == 1 ? release.Task : Task.FromResult(Result.Success(5));
        using var cts = new CancellationTokenSource();

        var abandoned = _sut.GetAsync("a", Fetch, cts.Token);
        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => abandoned);
        release.SetResult(Result.Failure<int>(DomainError.Unavailable("Lta")));
        await EmptiesAsync();
        var next = await _sut.GetAsync("a", Fetch, CancellationToken.None);

        Assert.Equal(5, next.Value);
    }

    [Fact]
    public async Task GetAsync_EveryCallerCancelsThenTheFetchThrows_TheFaultIsNotKept()
    {
        var release = new TaskCompletionSource<Result<int>>();
        var calls = 0;
        Task<Result<int>> Fetch() => ++calls == 1 ? release.Task : Task.FromResult(Result.Success(5));
        using var cts = new CancellationTokenSource();

        var abandoned = _sut.GetAsync("a", Fetch, cts.Token);
        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => abandoned);
        release.SetException(new InvalidOperationException("boom"));
        await EmptiesAsync();
        var next = await _sut.GetAsync("a", Fetch, CancellationToken.None);

        Assert.Equal(5, next.Value);
    }

    [Fact]
    public async Task GetAsync_MissAfterEntriesExpired_PrunesThem()
    {
        await _sut.GetAsync("a", () => Task.FromResult(Result.Success(1)), CancellationToken.None);
        await _sut.GetAsync("b", () => Task.FromResult(Result.Success(2)), CancellationToken.None);
        _clock.UtcNow = _clock.UtcNow.AddSeconds(20);

        await _sut.GetAsync("c", () => Task.FromResult(Result.Success(3)), CancellationToken.None);

        Assert.Equal(1, _sut.Count);
    }

    private async Task EmptiesAsync()
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (_sut.Count > 0 && DateTime.UtcNow < deadline)
            await Task.Delay(5);

        Assert.Equal(0, _sut.Count);
    }
}
