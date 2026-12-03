using Microsoft.Extensions.Options;
using OnLah.Infrastructure.Lta;
using Xunit;

namespace OnLah.IntegrationTests.Lta;

public sealed class LtaHttpClientSetupTests
{
    [Fact]
    public void ConfigureForLta_Options_SetBaseAddressTimeoutAndAccountKeyHeader()
    {
        using var client = new HttpClient();
        var options = Options.Create(new LtaOptions { AccountKey = "key-1", BaseUrl = "https://lta.test/api/", TimeoutSeconds = 7 });

        client.ConfigureForLta(options.Value);

        Assert.Equal(new Uri("https://lta.test/api/"), client.BaseAddress);
        Assert.Equal(TimeSpan.FromSeconds(7), client.Timeout);
        Assert.Equal("key-1", Assert.Single(client.DefaultRequestHeaders.GetValues("AccountKey")));
    }

    [Fact]
    public void ConfigureForLta_CalledTwice_KeepsASingleAccountKeyHeaderWithTheLatestKey()
    {
        using var client = new HttpClient();

        client.ConfigureForLta(new LtaOptions { AccountKey = "old", BaseUrl = "https://lta.test/" });
        client.ConfigureForLta(new LtaOptions { AccountKey = "new", BaseUrl = "https://lta.test/" });

        Assert.Equal("new", Assert.Single(client.DefaultRequestHeaders.GetValues("AccountKey")));
    }
}
