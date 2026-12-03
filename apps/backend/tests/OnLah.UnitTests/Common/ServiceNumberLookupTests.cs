using OnLah.Application.Common;
using Xunit;

namespace OnLah.UnitTests.Common;

public sealed class ServiceNumberLookupTests
{
    [Fact]
    public async Task LoadAsync_FoundAsGiven_DoesNotTryTheUppercaseNumber()
    {
        var asked = new List<string>();

        var (items, serviceNo) = await ServiceNumberLookup.LoadAsync("10e", n => Load(asked, n, found: ["row"]));

        Assert.Equal(["row"], items);
        Assert.Equal("10e", serviceNo);
        Assert.Equal(["10e"], asked);
    }

    [Fact]
    public async Task LoadAsync_NothingAsGivenButFoundInUppercase_ReturnsTheUppercaseNumber()
    {
        var asked = new List<string>();

        var (items, serviceNo) = await ServiceNumberLookup.LoadAsync("10e", n => Load(asked, n, found: n == "10E" ? ["row"] : []));

        Assert.Equal(["row"], items);
        Assert.Equal("10E", serviceNo);
        Assert.Equal(["10e", "10E"], asked);
    }

    [Fact]
    public async Task LoadAsync_NothingAsGivenAndAlreadyUppercase_AsksOnlyOnce()
    {
        var asked = new List<string>();

        var (items, serviceNo) = await ServiceNumberLookup.LoadAsync("197", n => Load(asked, n, found: []));

        Assert.Empty(items);
        Assert.Equal("197", serviceNo);
        Assert.Single(asked);
    }

    [Fact]
    public async Task LoadAsync_NothingUnderEitherCase_ReturnsEmptyWithTheNumberAsGiven()
    {
        var asked = new List<string>();

        var (items, serviceNo) = await ServiceNumberLookup.LoadAsync("10e", n => Load(asked, n, found: []));

        Assert.Empty(items);
        Assert.Equal("10e", serviceNo);
        Assert.Equal(["10e", "10E"], asked);
    }

    private static Task<IReadOnlyList<string>> Load(List<string> asked, string serviceNo, IReadOnlyList<string> found)
    {
        asked.Add(serviceNo);
        return Task.FromResult(found);
    }
}
