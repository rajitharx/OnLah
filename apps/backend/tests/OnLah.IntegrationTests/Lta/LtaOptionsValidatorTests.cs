using Microsoft.Extensions.Options;
using OnLah.Infrastructure.Lta;
using Xunit;

namespace OnLah.IntegrationTests.Lta;

public sealed class LtaOptionsValidatorTests
{
    private static readonly LtaOptionsValidator Sut = new();

    [Fact]
    public void Validate_CompleteOptions_Succeeds()
    {
        var options = new LtaOptions { AccountKey = "key", BaseUrl = "https://datamall2.mytransport.sg" };

        var result = Sut.Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_MissingAccountKey_FailsNamingTheSetting(string? accountKey)
    {
        var options = new LtaOptions { AccountKey = accountKey!, BaseUrl = "https://datamall2.mytransport.sg" };

        var result = Sut.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains("Lta:AccountKey", result.FailureMessage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not a url")]
    [InlineData("/relative/path")]
    public void Validate_MissingOrNonAbsoluteBaseUrl_FailsNamingTheSetting(string? baseUrl)
    {
        var options = new LtaOptions { AccountKey = "key", BaseUrl = baseUrl! };

        var result = Sut.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains("Lta:BaseUrl", result.FailureMessage);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_NonPositiveTimeout_FailsNamingTheSetting(int timeoutSeconds)
    {
        var options = new LtaOptions
        {
            AccountKey = "key",
            BaseUrl = "https://datamall2.mytransport.sg",
            TimeoutSeconds = timeoutSeconds,
        };

        var result = Sut.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains("Lta:TimeoutSeconds", result.FailureMessage);
    }
}
