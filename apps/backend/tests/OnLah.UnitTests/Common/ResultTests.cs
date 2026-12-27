using OnLah.Domain.Common;
using Xunit;

namespace OnLah.UnitTests.Common;

public sealed class ResultTests
{
    [Fact]
    public void Value_SuccessfulResult_ReturnsTheValue()
    {
        Result<int> result = 42;

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void Value_FailedResult_Throws()
    {
        Result<int> result = DomainError.Unavailable("Lta");

        Assert.True(result.IsFailure);
        Assert.Equal("Lta.Unavailable", result.Error.Code);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }
}
