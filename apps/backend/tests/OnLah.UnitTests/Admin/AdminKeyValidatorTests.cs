using OnLah.Application.Admin;
using Xunit;

namespace OnLah.UnitTests.Admin;

public sealed class AdminKeyValidatorTests
{
    [Fact]
    public void IsValid_MatchingKey_ReturnsTrue()
    {
        var sut = new AdminKeyValidator("correct-horse-battery");

        Assert.True(sut.IsValid("correct-horse-battery"));
    }

    [Fact]
    public void IsValid_WrongKey_ReturnsFalse()
    {
        var sut = new AdminKeyValidator("correct-horse-battery");

        Assert.False(sut.IsValid("wrong-key"));
    }

    [Fact]
    public void IsValid_KeyWithDifferentLength_ReturnsFalse()
    {
        var sut = new AdminKeyValidator("correct-horse-battery");

        Assert.False(sut.IsValid("correct"));
    }

    [Fact]
    public void IsValid_MissingProvidedKey_ReturnsFalse()
    {
        var sut = new AdminKeyValidator("correct-horse-battery");

        Assert.False(sut.IsValid(null));
    }

    [Fact]
    public void IsValid_NoConfiguredKey_ReturnsFalseEvenForEmptyInput()
    {
        var sut = new AdminKeyValidator(null);

        Assert.False(sut.IsValid(null));
        Assert.False(sut.IsValid(""));
    }

    [Fact]
    public void IsConfigured_KeyPresent_ReturnsTrue()
    {
        var sut = new AdminKeyValidator("correct-horse-battery");

        Assert.True(sut.IsConfigured);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void IsConfigured_KeyMissingOrEmpty_ReturnsFalse(string? configuredKey)
    {
        var sut = new AdminKeyValidator(configuredKey);

        Assert.False(sut.IsConfigured);
    }

    [Theory]
    [InlineData(" ")]
    [InlineData("   ")]
    public void IsConfigured_WhitespaceOnlyKey_ReturnsFalse(string configuredKey)
    {
        var sut = new AdminKeyValidator(configuredKey);

        Assert.False(sut.IsConfigured);
        Assert.False(sut.IsValid(configuredKey));
    }

    [Fact]
    public void IsValid_MultiByteKeyMatchingItself_ReturnsTrue()
    {
        var sut = new AdminKeyValidator("cl\u00e9-\u5bc6\u7801-\U0001F511");

        Assert.True(sut.IsValid("cl\u00e9-\u5bc6\u7801-\U0001F511"));
    }

    [Fact]
    public void IsValid_DifferentKeyOfTheSameLength_ReturnsFalse()
    {
        var sut = new AdminKeyValidator("correct-horse-battery");

        Assert.False(sut.IsValid("correct-horse-batterz"));
    }
}
