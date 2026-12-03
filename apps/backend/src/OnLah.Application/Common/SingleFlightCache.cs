using OnLah.Application.Common.Interfaces;
using OnLah.Domain.Common;

namespace OnLah.Application.Common;

/// <summary>
/// Keeps each successful result for a time to live and lets concurrent callers for one key share a single fetch.
/// A failed result or a thrown fault is dropped so the next call retries, and a caller that cancels stops waiting
/// without cancelling the fetch the others are waiting on. The fetch runs outside the lock, so a slow start cannot
/// hold up calls for other keys. Expired entries are pruned on a miss at most once per lifetime, so a dead entry can
/// linger for up to about twice the time to live.
/// </summary>
internal sealed class SingleFlightCache<TKey, TValue>(IClock clock, TimeSpan timeToLive)
    where TKey : notnull
{
    private readonly Lock _gate = new();
    private readonly Dictionary<TKey, Entry> _entries = [];
    private DateTimeOffset _nextPrune;

    /// <summary>The number of stored entries, read by the tests to see pruning and eviction.</summary>
    internal int Count
    {
        get
        {
            lock (_gate)
                return _entries.Count;
        }
    }

    public async Task<Result<TValue>> GetAsync(
        TKey key,
        Func<Task<Result<TValue>>> fetch,
        CancellationToken cancellationToken)
    {
        var (entry, startsFetch) = GetOrAdd(key);
        if (startsFetch)
            _ = RunFetchAsync(key, entry, fetch);

        return await entry.Completion.Task.WaitAsync(cancellationToken);
    }

    private (Entry Entry, bool StartsFetch) GetOrAdd(TKey key)
    {
        lock (_gate)
        {
            var now = clock.UtcNow;
            if (_entries.TryGetValue(key, out var existing) && existing.ExpiresAt > now)
                return (existing, false);

            PruneExpiredOncePerLifetime(now);
            var entry = new Entry(
                new TaskCompletionSource<Result<TValue>>(TaskCreationOptions.RunContinuationsAsynchronously),
                now + timeToLive);
            _entries[key] = entry;
            return (entry, true);
        }
    }

    // Scanning every entry on every miss would cost more than the entries it frees, so scan once per lifetime.
    private void PruneExpiredOncePerLifetime(DateTimeOffset now)
    {
        if (now < _nextPrune)
            return;

        foreach (var key in _entries.Where(e => e.Value.ExpiresAt <= now).Select(e => e.Key).ToList())
            _entries.Remove(key);
        _nextPrune = now + timeToLive;
    }

    // The fetch's owner drops a failed result or a fault, not the callers waiting on it: every one of them may have
    // cancelled, and the next call must still retry.
    private async Task RunFetchAsync(TKey key, Entry entry, Func<Task<Result<TValue>>> fetch)
    {
        try
        {
            var result = await fetch();
            if (result.IsFailure)
                Evict(key, entry);
            entry.Completion.SetResult(result);
        }
        catch (Exception ex)
        {
            Evict(key, entry);
            entry.Completion.SetException(ex);
            _ = entry.Completion.Task.Exception;
        }
    }

    private void Evict(TKey key, Entry entry)
    {
        lock (_gate)
        {
            if (_entries.TryGetValue(key, out var current) && ReferenceEquals(current, entry))
                _entries.Remove(key);
        }
    }

    private sealed record Entry(TaskCompletionSource<Result<TValue>> Completion, DateTimeOffset ExpiresAt);
}
