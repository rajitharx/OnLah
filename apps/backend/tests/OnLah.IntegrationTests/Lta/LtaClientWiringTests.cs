using System.Net;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OnLah.Application.Common.Interfaces;
using OnLah.Infrastructure.Extensions;
using OnLah.Infrastructure.Lta;
using OnLah.IntegrationTests.Common;
using Xunit;

namespace OnLah.IntegrationTests.Lta;

public sealed class LtaClientWiringTests
{
    [Fact]
    public async Task CachedArrivalClient_TwoUncachedStops_ResolvesTheTypedClientForEachFetch()
    {
        var created = 0;
        using var provider = BuildProvider(services => services.AddTransient(_ =>
        {
            created++;
            return NewLtaBusClient();
        }));
        var singleton = provider.GetRequiredService<ILtaBusClient>();

        await singleton.GetArrivalsAsync("01012");
        await singleton.GetArrivalsAsync("01013");

        Assert.Equal(2, created);
    }

    [Fact]
    public async Task CachedTrainAlertClient_TwoFetches_ResolvesTheTypedClientForEachFetch()
    {
        var created = 0;
        using var provider = BuildProvider(
            services => services.AddTransient(_ =>
            {
                created++;
                return NewLtaTrainAlertClient();
            }),
            ("Lta:TrainAlertCacheSeconds", "0"));
        var singleton = provider.GetRequiredService<ILtaTrainAlertClient>();

        await singleton.GetAlertsAsync();
        await singleton.GetAlertsAsync();

        Assert.Equal(2, created);
    }

    private static ServiceProvider BuildProvider(
        Action<IServiceCollection> overrides,
        params (string Key, string Value)[] settings)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=unused",
                ["Lta:AccountKey"] = "test-account-key",
                ["Lta:BaseUrl"] = "https://lta.test/",
            })
            .AddInMemoryCollection(settings.ToDictionary(setting => setting.Key, setting => (string?)setting.Value))
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructureServices(configuration);
        overrides(services);
        return services.BuildServiceProvider();
    }

    private static LtaBusClient NewLtaBusClient() =>
        new(new HttpClient(Handler("""{"BusStopCode":"01012","Services":[]}""")), Lta(), NullLogger<LtaBusClient>.Instance);

    private static LtaTrainAlertClient NewLtaTrainAlertClient() =>
        new(new HttpClient(Handler("""{"value":{"Status":1,"AffectedSegments":[],"Message":[]}}""")), Lta(),
            NullLogger<LtaTrainAlertClient>.Instance);

    private static IOptions<LtaOptions> Lta() =>
        Options.Create(new LtaOptions { AccountKey = "test-account-key", BaseUrl = "https://lta.test/" });

    private static FakeHttpMessageHandler Handler(string body) =>
        new(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        }));
}
