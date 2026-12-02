using OnLah.Application.Common;
using Xunit;

namespace OnLah.UnitTests.Common;

public sealed class HhmmTimeTests
{
    [Theory]
    [InlineData("0000", 0)]
    [InlineData("0530", 330)]
    [InlineData("2359", 1439)]
    public void TryParse_ValidTime_ReturnsMinutesSinceMidnight(string value, int expected)
    {
        var parsed = HhmmTime.TryParse(value, out var minutes);

        Assert.True(parsed);
        Assert.Equal(expected, minutes);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("-")]
    [InlineData("-059")]
    [InlineData("+123")]
    [InlineData(" 123")]
    [InlineData("123 ")]
    [InlineData("12:30")]
    [InlineData("530")]
    [InlineData("05300")]
    [InlineData("2400")]
    [InlineData("1260")]
    [InlineData("ab12")]
    [InlineData("１２３４")]
    public void TryParse_NotAFourDigitClockTime_ReturnsFalse(string? value)
    {
        var parsed = HhmmTime.TryParse(value, out _);

        Assert.False(parsed);
    }
}
