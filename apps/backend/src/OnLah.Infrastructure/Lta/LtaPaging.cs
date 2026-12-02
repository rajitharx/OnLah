using System.Runtime.CompilerServices;

namespace OnLah.Infrastructure.Lta;

/// <summary>
/// LTA lists large datasets 500 rows at a time, selected by <c>$skip</c>. The loop stops at the first short page.
/// A full page every time means LTA is ignoring <c>$skip</c> or the dataset outgrew the cap, and either way the copy
/// would be wrong, so it fails instead of looping on. The cap allows MaxPages full pages plus the short page that
/// ends them. The largest dataset, BusRoutes, is about 55 pages.
/// </summary>
internal static class LtaPaging
{
    internal const int PageSize = 500;
    internal const int MaxPages = 200;

    internal static async IAsyncEnumerable<T> ReadAllAsync<T>(
        Func<int, CancellationToken, Task<IReadOnlyList<T>>> fetchPage,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        for (var page = 0; ; page++)
        {
            var items = await fetchPage(page * PageSize, cancellationToken);
            foreach (var item in items)
                yield return item;

            if (items.Count < PageSize)
                yield break;

            if (page == MaxPages)
                throw new InvalidOperationException(
                    $"LTA still returned full pages after {MaxPages} pages of {PageSize}, so the dataset was not read to its end.");
        }
    }
}
