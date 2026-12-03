using NSubstitute;
using OnLah.Application.Common;
using OnLah.Domain.BusStops;
using Xunit;

namespace OnLah.UnitTests.Common;

public sealed class StopLookupTests
{
    private readonly IBusStopRepository _stops = Substitute.For<IBusStopRepository>();

    [Fact]
    public async Task ByCodeAsync_RepeatedCodes_AsksForEachCodeOnceAndKeysTheResultByCode()
    {
        IEnumerable<string>? asked = null;
        _stops.GetByCodesAsync(Arg.Do<IEnumerable<string>>(codes => asked = codes.ToList()), Arg.Any<CancellationToken>())
            .Returns([BusStop.Create("10001", "Rd", "One", 1.3, 103.8), BusStop.Create("10002", "Rd", "Two", 1.3, 103.8)]);

        var byCode = await _stops.ByCodeAsync(["10001", "10002", "10001"], CancellationToken.None);

        Assert.Equal(["10001", "10002"], asked);
        Assert.Equal("One", byCode["10001"].Description);
        Assert.Equal("Two", byCode["10002"].Description);
    }

    [Fact]
    public async Task ByCodeAsync_CodeMissingFromTheTable_IsNotInTheResult()
    {
        _stops.GetByCodesAsync(Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
            .Returns([BusStop.Create("10001", "Rd", "One", 1.3, 103.8)]);

        var byCode = await _stops.ByCodeAsync(["10001", "99999"], CancellationToken.None);

        Assert.False(byCode.ContainsKey("99999"));
        Assert.Single(byCode);
    }

    [Fact]
    public async Task ByCodeAsync_NoCodes_ReturnsAnEmptyLookup()
    {
        _stops.GetByCodesAsync(Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>()).Returns([]);

        var byCode = await _stops.ByCodeAsync([], CancellationToken.None);

        Assert.Empty(byCode);
    }
}
