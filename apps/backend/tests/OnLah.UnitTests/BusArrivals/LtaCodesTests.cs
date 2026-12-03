using OnLah.Application.BusArrivals;
using Xunit;

namespace OnLah.UnitTests.BusArrivals;

public sealed class LtaCodesTests
{
    [Theory]
    [InlineData("SEA", CrowdLevel.SeatsAvailable)]
    [InlineData("SDA", CrowdLevel.StandingAvailable)]
    [InlineData("LSD", CrowdLevel.LimitedStanding)]
    public void TryParseLoad_KnownCode_ReturnsTheLevel(string code, CrowdLevel expected)
    {
        Assert.True(LtaCodes.TryParseLoad(code, out var load));
        Assert.Equal(expected, load);
    }

    [Theory]
    [InlineData("SD", BusType.SingleDeck)]
    [InlineData("DD", BusType.DoubleDeck)]
    [InlineData("BD", BusType.Bendy)]
    public void TryParseType_KnownCode_ReturnsTheType(string code, BusType expected)
    {
        Assert.True(LtaCodes.TryParseType(code, out var type));
        Assert.Equal(expected, type);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("sea")]
    [InlineData("XYZ")]
    public void TryParseLoad_UnknownOrMissingCode_ReturnsFalse(string? code)
    {
        Assert.False(LtaCodes.TryParseLoad(code, out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("dd")]
    [InlineData("TD")]
    public void TryParseType_UnknownOrMissingCode_ReturnsFalse(string? code)
    {
        Assert.False(LtaCodes.TryParseType(code, out _));
    }

    [Theory]
    [InlineData(CrowdLevel.SeatsAvailable)]
    [InlineData(CrowdLevel.StandingAvailable)]
    [InlineData(CrowdLevel.LimitedStanding)]
    public void LoadCode_EveryLevel_RoundTripsThroughTryParseLoad(CrowdLevel level)
    {
        Assert.True(LtaCodes.TryParseLoad(LtaCodes.LoadCode(level), out var parsed));
        Assert.Equal(level, parsed);
    }

    [Theory]
    [InlineData(BusType.SingleDeck)]
    [InlineData(BusType.DoubleDeck)]
    [InlineData(BusType.Bendy)]
    public void TypeCode_EveryType_RoundTripsThroughTryParseType(BusType type)
    {
        Assert.True(LtaCodes.TryParseType(LtaCodes.TypeCode(type), out var parsed));
        Assert.Equal(type, parsed);
    }

    [Fact]
    public void LoadCode_ValueOutsideTheEnum_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LtaCodes.LoadCode((CrowdLevel)99));
    }

    [Fact]
    public void TypeCode_ValueOutsideTheEnum_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LtaCodes.TypeCode((BusType)99));
    }
}
