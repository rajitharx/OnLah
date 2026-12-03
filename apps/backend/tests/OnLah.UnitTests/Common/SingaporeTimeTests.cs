using OnLah.Domain.Common;
using Xunit;

namespace OnLah.UnitTests.Common;

public sealed class SingaporeTimeTests
{
    [Fact]
    public void Offset_IsEightHoursAheadOfUtcAllYear()
    {
        Assert.Equal(TimeSpan.FromHours(8), SingaporeTime.Offset);
    }

    [Theory]
    [InlineData("2026-01-15T00:00:00Z", "2026-01-15T08:00:00+08:00")]
    [InlineData("2026-07-15T16:30:00Z", "2026-07-16T00:30:00+08:00")]
    public void ToLocal_UtcInstant_ReadsAsSingaporeClockTime(string utc, string expected)
    {
        var local = SingaporeTime.ToLocal(DateTimeOffset.Parse(utc));

        Assert.Equal(DateTimeOffset.Parse(expected), local);
        Assert.Equal(TimeSpan.FromHours(8), local.Offset);
    }
}
