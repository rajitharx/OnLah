using System.Net;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OnLah.Application.BusArrivals;
using OnLah.Domain.Common;
using OnLah.Infrastructure.Lta;
using OnLah.IntegrationTests.Common;
using Xunit;

namespace OnLah.IntegrationTests.Lta;

public sealed class LtaBusClientTests
{
    private const string ValidBody = """
        {"BusStopCode":"83139","Services":[{"ServiceNo":"15","Operator":"GAS",
        "NextBus":{"EstimatedArrival":"2026-10-17T10:05:00+08:00","Monitored":1,"Load":"SEA","Feature":"","Type":"SD"},
        "NextBus2":{"EstimatedArrival":"","Monitored":0,"Load":"","Feature":"","Type":""},
        "NextBus3":{"EstimatedArrival":"","Monitored":0,"Load":"","Feature":"","Type":""}}]}
        """;

    [Fact]
    public async Task GetArrivalsAsync_ValidResponse_ReturnsMappedServices()
    {
        var client = CreateClient(new FakeHttpMessageHandler(_ => Respond(HttpStatusCode.OK, ValidBody)));

        var result = await client.GetArrivalsAsync("83139");

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!);
        Assert.Equal("15", result.Value![0].ServiceNo);
        Assert.Equal(CrowdLevel.SeatsAvailable, result.Value[0].NextBus!.Load);
    }

    [Fact]
    public async Task GetArrivalsAsync_AnyRequest_SendsConfiguredAccountKey()
    {
        var handler = new FakeHttpMessageHandler(_ => Respond(HttpStatusCode.OK, ValidBody));
        var client = CreateClient(handler);

        await client.GetArrivalsAsync("83139");

        Assert.Equal("test-account-key", handler.Requests[0].Headers.GetValues("AccountKey").Single());
    }

    // Hard rule: Bus Arrival calls use the v3 endpoint. v2 is retired and has a different shape.
    [Fact]
    public async Task GetArrivalsAsync_AnyRequest_CallsTheV3BusArrivalEndpointWithTheStopCode()
    {
        var handler = new FakeHttpMessageHandler(_ => Respond(HttpStatusCode.OK, ValidBody));
        var client = CreateClient(handler);

        await client.GetArrivalsAsync("83139");

        var uri = handler.Requests[0].RequestUri!;
        Assert.Equal("/ltaodataservice/v3/BusArrival", uri.AbsolutePath);
        Assert.Equal("83139", System.Web.HttpUtility.ParseQueryString(uri.Query)["BusStopCode"]);
    }

    [Fact]
    public async Task GetArrivalsAsync_NonSuccessStatus_ReturnsUnavailable()
    {
        var client = CreateClient(new FakeHttpMessageHandler(_ =>
            Respond(HttpStatusCode.InternalServerError, "")));

        var result = await client.GetArrivalsAsync("83139");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorKind.Unavailable, result.Error.Kind);
    }

    [Fact]
    public async Task GetArrivalsAsync_TransportFailure_ReturnsUnavailable()
    {
        var client = CreateClient(new FakeHttpMessageHandler(_ =>
            throw new HttpRequestException("connection refused")));

        var result = await client.GetArrivalsAsync("83139");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorKind.Unavailable, result.Error.Kind);
    }

    [Fact]
    public async Task GetArrivalsAsync_MalformedJson_ReturnsUnavailable()
    {
        var client = CreateClient(new FakeHttpMessageHandler(_ =>
            Respond(HttpStatusCode.OK, "{\"Services\":[")));

        var result = await client.GetArrivalsAsync("83139");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorKind.Unavailable, result.Error.Kind);
    }

    [Fact]
    public async Task GetArrivalsAsync_EmptyBody_ReturnsNoServices()
    {
        var client = CreateClient(new FakeHttpMessageHandler(_ => Respond(HttpStatusCode.OK, "")));

        var result = await client.GetArrivalsAsync("83139");

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!);
    }

    [Fact]
    public async Task GetArrivalsAsync_UnparseableTimestamp_LeavesThatBusOut()
    {
        var body = ValidBody.Replace("2026-10-17T10:05:00+08:00", "not-a-time");
        var client = CreateClient(new FakeHttpMessageHandler(_ => Respond(HttpStatusCode.OK, body)));

        var result = await client.GetArrivalsAsync("83139");

        Assert.True(result.IsSuccess);
        Assert.Null(Assert.Single(result.Value!).NextBus);
    }

    [Fact]
    public async Task GetArrivalsAsync_MissingLaterBuses_ReturnsFirstBusOnly()
    {
        const string body = """
            {"BusStopCode":"83139","Services":[{"ServiceNo":"15","Operator":"GAS",
            "NextBus":{"EstimatedArrival":"2026-10-17T10:05:00+08:00","Monitored":1,"Load":"SEA","Feature":"","Type":"SD"}}]}
            """;
        var client = CreateClient(new FakeHttpMessageHandler(_ => Respond(HttpStatusCode.OK, body)));

        var result = await client.GetArrivalsAsync("83139");

        Assert.True(result.IsSuccess);
        var service = Assert.Single(result.Value!);
        Assert.NotNull(service.NextBus);
        Assert.Null(service.NextBus2);
        Assert.Null(service.NextBus3);
    }

    [Fact]
    public async Task GetArrivalsAsync_BusesHeadingToDifferentTerminals_KeepsEachBusDestinationCode()
    {
        const string body = """
            {"BusStopCode":"66271","Services":[{"ServiceNo":"136","Operator":"GAS",
            "NextBus":{"EstimatedArrival":"2026-10-17T10:05:00+08:00","Monitored":1,"Load":"SEA","Feature":"","Type":"SD","DestinationCode":"11111"},
            "NextBus2":{"EstimatedArrival":"2026-10-17T10:09:00+08:00","Monitored":1,"Load":"SEA","Feature":"","Type":"SD","DestinationCode":"22222"},
            "NextBus3":{"EstimatedArrival":"2026-10-17T10:12:00+08:00","Monitored":1,"Load":"SEA","Feature":"","Type":"SD","DestinationCode":""}}]}
            """;
        var client = CreateClient(new FakeHttpMessageHandler(_ => Respond(HttpStatusCode.OK, body)));

        var service = Assert.Single((await client.GetArrivalsAsync("66271")).Value!);

        Assert.Equal("11111", service.NextBus!.DestinationCode);
        Assert.Equal("22222", service.NextBus2!.DestinationCode);
        Assert.Null(service.NextBus3!.DestinationCode);
    }

    [Theory]
    [InlineData("SEA", "SD", CrowdLevel.SeatsAvailable, BusType.SingleDeck)]
    [InlineData("SDA", "DD", CrowdLevel.StandingAvailable, BusType.DoubleDeck)]
    [InlineData("LSD", "BD", CrowdLevel.LimitedStanding, BusType.Bendy)]
    public async Task GetArrivalsAsync_KnownLoadAndTypeCodes_MapAndLogNothing(
        string load, string type, CrowdLevel expectedLoad, BusType expectedType)
    {
        var logger = new RecordingLogger<LtaBusClient>();
        var body = ValidBody.Replace("\"Load\":\"SEA\"", $"\"Load\":\"{load}\"").Replace("\"Type\":\"SD\"", $"\"Type\":\"{type}\"");
        Assert.Contains($"\"Load\":\"{load}\"", body);
        Assert.Contains($"\"Type\":\"{type}\"", body);
        var client = CreateClient(new FakeHttpMessageHandler(_ => Respond(HttpStatusCode.OK, body)), logger);

        var result = await client.GetArrivalsAsync("83139");

        var timing = result.Value![0].NextBus!;
        Assert.Equal(expectedLoad, timing.Load);
        Assert.Equal(expectedType, timing.Type);
        Assert.DoesNotContain(logger.Entries, entry => entry.Level >= LogLevel.Warning);
    }

    [Fact]
    public async Task GetArrivalsAsync_UnknownLoadCode_StillMapsToSeatsAvailableButWarns()
    {
        var logger = new RecordingLogger<LtaBusClient>();
        var body = ValidBody.Replace("\"Load\":\"SEA\"", "\"Load\":\"XYZ\"");
        var client = CreateClient(new FakeHttpMessageHandler(_ => Respond(HttpStatusCode.OK, body)), logger);

        var result = await client.GetArrivalsAsync("83139");

        Assert.Equal(CrowdLevel.SeatsAvailable, result.Value![0].NextBus!.Load);
        var warning = Assert.Single(logger.Entries, entry => entry.Level == LogLevel.Warning);
        Assert.Contains("Load", warning.Message);
        Assert.Contains("XYZ", warning.Message);
    }

    [Fact]
    public async Task GetArrivalsAsync_UnknownBusType_StillMapsToSingleDeckButWarns()
    {
        var logger = new RecordingLogger<LtaBusClient>();
        var body = ValidBody.Replace("\"Type\":\"SD\"", "\"Type\":\"TD\"");
        var client = CreateClient(new FakeHttpMessageHandler(_ => Respond(HttpStatusCode.OK, body)), logger);

        var result = await client.GetArrivalsAsync("83139");

        Assert.Equal(BusType.SingleDeck, result.Value![0].NextBus!.Type);
        var warning = Assert.Single(logger.Entries, entry => entry.Level == LogLevel.Warning);
        Assert.Contains("Type", warning.Message);
        Assert.Contains("TD", warning.Message);
    }

    [Fact]
    public async Task GetLiveArrivalsAsync_UnknownLoadCode_WarnsToo()
    {
        var logger = new RecordingLogger<LtaBusClient>();
        var body = ValidBody.Replace("\"Load\":\"SEA\"", "\"Load\":\"XYZ\"");
        var client = CreateClient(new FakeHttpMessageHandler(_ => Respond(HttpStatusCode.OK, body)), logger);

        await client.GetLiveArrivalsAsync("83139");

        Assert.Single(logger.Entries, entry => entry.Level == LogLevel.Warning && entry.Message.Contains("XYZ"));
    }

    [Fact]
    public async Task GetArrivalsAsync_CodeWithLineBreaksAndSeparators_HasThemReplacedInTheLog()
    {
        var logger = new RecordingLogger<LtaBusClient>();
        const string hostile = "X\\r\\n\\u2028\\u2029\\u0085forged";
        var body = ValidBody.Replace("\"Load\":\"SEA\"", $"\"Load\":\"{hostile}\"");
        var client = CreateClient(new FakeHttpMessageHandler(_ => Respond(HttpStatusCode.OK, body)), logger);

        await client.GetArrivalsAsync("83139");

        var warning = Assert.Single(logger.Entries, entry => entry.Level == LogLevel.Warning);
        Assert.Contains("'X?????forged'", warning.Message);
    }

    [Fact]
    public async Task GetArrivalsAsync_VeryLongCode_IsShortenedInTheLog()
    {
        var logger = new RecordingLogger<LtaBusClient>();
        var body = ValidBody.Replace("\"Load\":\"SEA\"", $"\"Load\":\"{new string('A', 60)}\"");
        var client = CreateClient(new FakeHttpMessageHandler(_ => Respond(HttpStatusCode.OK, body)), logger);

        await client.GetArrivalsAsync("83139");

        var warning = Assert.Single(logger.Entries, entry => entry.Level == LogLevel.Warning);
        Assert.Contains($"'{new string('A', 20)}'", warning.Message);
    }

    [Fact]
    public async Task GetArrivalsAndGetLiveArrivals_SameBuses_AgreeOnLoadTypeFeatureMonitoringAndDestination()
    {
        const string body = """
            {"BusStopCode":"83139","Services":[{"ServiceNo":"15","Operator":"GAS",
            "NextBus":{"EstimatedArrival":"2026-10-17T10:05:00+08:00","Monitored":1,"Load":"SDA","Feature":"WAB","Type":"DD","DestinationCode":"11111"},
            "NextBus2":{"EstimatedArrival":"2026-10-17T10:09:00+08:00","Monitored":0,"Load":"LSD","Feature":"","Type":"BD","DestinationCode":""},
            "NextBus3":{"EstimatedArrival":"","Monitored":0,"Load":"","Feature":"","Type":""}}]}
            """;
        var client = CreateClient(new FakeHttpMessageHandler(_ => Respond(HttpStatusCode.OK, body)));

        var arrivals = (await client.GetArrivalsAsync("83139")).Value![0];
        var live = (await client.GetLiveArrivalsAsync("83139")).Value![0];

        var fromArrivals = new[] { arrivals.NextBus!, arrivals.NextBus2! }
            .Select(t => (t.EstimatedArrival, t.Load, t.IsWheelchairAccessible, t.Type, t.IsMonitored, t.DestinationCode));
        var fromLive = live.Buses
            .Select(b => (b.EstimatedArrival, b.Load, b.IsWheelchairAccessible, b.Type, b.IsMonitored, b.DestinationCode));
        Assert.Equal(2, live.Buses.Count);
        Assert.Equal(fromArrivals, fromLive);
        Assert.Equal(CrowdLevel.StandingAvailable, live.Buses[0].Load);
        Assert.True(live.Buses[0].IsWheelchairAccessible);
        Assert.Null(live.Buses[1].DestinationCode);
    }

    private static LtaBusClient CreateClient(FakeHttpMessageHandler handler, ILogger<LtaBusClient>? logger = null)
    {
        var options = Options.Create(new LtaOptions
        {
            AccountKey = "test-account-key",
            BaseUrl = "https://lta.test/"
        });

        return new LtaBusClient(new HttpClient(handler), options, logger ?? NullLogger<LtaBusClient>.Instance);
    }

    private static Task<HttpResponseMessage> Respond(HttpStatusCode status, string body) =>
        Task.FromResult(new HttpResponseMessage(status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        });
}
