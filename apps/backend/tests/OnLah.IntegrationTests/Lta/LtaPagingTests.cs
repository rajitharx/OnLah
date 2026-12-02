using OnLah.Infrastructure.Lta;
using Xunit;

namespace OnLah.IntegrationTests.Lta;

public sealed class LtaPagingTests
{
    [Fact]
    public async Task ReadAllAsync_ShortSecondPage_StopsThereAndAsksForEachSkip()
    {
        var skips = new List<int>();

        var items = await ReadAsync((skip, _) =>
        {
            skips.Add(skip);
            return Task.FromResult<IReadOnlyList<int>>(Enumerable.Repeat(skip, skip == 0 ? LtaPaging.PageSize : 3).ToList());
        });

        Assert.Equal(LtaPaging.PageSize + 3, items.Count);
        Assert.Equal([0, LtaPaging.PageSize], skips);
    }

    [Fact]
    public async Task ReadAllAsync_FullPageThenEmptyPage_StopsAtTheEmptyPage()
    {
        var skips = new List<int>();

        var items = await ReadAsync((skip, _) =>
        {
            skips.Add(skip);
            return Task.FromResult<IReadOnlyList<int>>(skip == 0 ? Enumerable.Range(0, LtaPaging.PageSize).ToList() : []);
        });

        Assert.Equal(LtaPaging.PageSize, items.Count);
        Assert.Equal(2, skips.Count);
    }

    [Fact]
    public async Task ReadAllAsync_EveryPageFull_ThrowsAfterTheMaximumNumberOfPages()
    {
        var fetches = 0;

        var failure = await Assert.ThrowsAsync<InvalidOperationException>(() => ReadAsync((_, _) =>
        {
            fetches++;
            return Task.FromResult<IReadOnlyList<int>>(Enumerable.Range(0, LtaPaging.PageSize).ToList());
        }));

        Assert.Equal(LtaPaging.MaxPages + 1, fetches);
        Assert.Contains("pages", failure.Message);
    }

    [Fact]
    public async Task ReadAllAsync_ExactlyMaxPagesThenAnEmptyPage_ReadsEverything()
    {
        var items = await ReadAsync((skip, _) => Task.FromResult<IReadOnlyList<int>>(
            skip < LtaPaging.MaxPages * LtaPaging.PageSize ? Enumerable.Range(0, LtaPaging.PageSize).ToList() : []));

        Assert.Equal(LtaPaging.MaxPages * LtaPaging.PageSize, items.Count);
    }

    [Fact]
    public async Task ReadAllAsync_CancelledToken_ThrowsOperationCanceled()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ReadAsync((_, token) =>
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult<IReadOnlyList<int>>([]);
        }, cts.Token));
    }

    private static async Task<List<int>> ReadAsync(
        Func<int, CancellationToken, Task<IReadOnlyList<int>>> fetchPage,
        CancellationToken cancellationToken = default)
    {
        var items = new List<int>();
        await foreach (var item in LtaPaging.ReadAllAsync(fetchPage, cancellationToken))
            items.Add(item);

        return items;
    }
}
