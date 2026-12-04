using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OnLah.Infrastructure.Lta;
using OnLah.IntegrationTests.Common;
using Xunit;

namespace OnLah.IntegrationTests.Lta;

public sealed class LtaBusStopClientTests
{
    private const string StopItem =
        "{\"BusStopCode\":\"01012\",\"RoadName\":\"Victoria St\",\"Description\":\"Hotel Grand Pacific\"," +
        "\"Latitude\":1.29684825487647,\"Longitude\":103.85253591654006}";

    [Fact]
    public async Task GetAllStopsAsync_MapsPublishedFieldsToTheStop()
    {
        var handler = new FakeHttpMessageHandler(_ => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"value\":[" + StopItem + "]}", Encoding.UTF8, "application/json"),
            }));
        var options = Options.Create(new LtaOptions { AccountKey = "test-account-key", BaseUrl = "https://lta.test/" });
        var client = new LtaBusStopClient(new HttpClient(handler), options, NullLogger<LtaBusStopClient>.Instance);

        var stops = new List<OnLah.Domain.BusStops.BusStop>();
        await foreach (var stop in client.GetAllStopsAsync())
            stops.Add(stop);

        var mapped = Assert.Single(stops);
        Assert.Equal("01012", mapped.BusStopCode);
        Assert.Equal("Victoria St", mapped.RoadName);
        Assert.Equal("Hotel Grand Pacific", mapped.Description);
        Assert.Equal(1.29684825487647, mapped.Latitude);
        Assert.Equal(103.85253591654006, mapped.Longitude);
    }
}
