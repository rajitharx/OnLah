using OnLah.Infrastructure.Lta;
using Xunit;

namespace OnLah.IntegrationTests.Lta;

public sealed class LtaTimestampTests
{
    private static readonly TimeSpan Sgt = TimeSpan.FromHours(8);

    [Fact]
    public void TryParse_StampWithOffset_KeepsThatOffset()
    {
        var parsed = LtaTimestamp.TryParse("2026-10-17T10:05:00+08:00", out var value);

        Assert.True(parsed);
        Assert.Equal(new DateTimeOffset(2026, 10, 17, 10, 5, 0, Sgt), value);
        Assert.Equal(Sgt, value.Offset);
    }

    [Fact]
    public void TryParse_UtcStamp_KeepsTheInstantWithAZeroOffset()
    {
        var parsed = LtaTimestamp.TryParse("2026-10-17T02:05:00Z", out var value);

        Assert.True(parsed);
        Assert.Equal(new DateTimeOffset(2026, 10, 17, 10, 5, 0, Sgt), value);
        Assert.Equal(TimeSpan.Zero, value.Offset);
    }

    [Theory]
    [InlineData("2026-10-17 17:10:00")]
    [InlineData("2026-10-17T17:10:00")]
    public void TryParse_StampWithoutOffset_IsSingaporeTimeWhateverTheHostZone(string raw)
    {
        var parsed = LtaTimestamp.TryParse(raw, out var value);

        Assert.True(parsed);
        Assert.Equal(new DateTimeOffset(2026, 10, 17, 17, 10, 0, Sgt), value);
        Assert.Equal(Sgt, value.Offset);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-a-time")]
    public void TryParse_MissingOrGarbage_ReturnsFalse(string? raw)
    {
        var parsed = LtaTimestamp.TryParse(raw, out _);

        Assert.False(parsed);
    }
}
