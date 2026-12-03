using System.Net;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OnLah.Application.TrainAlerts;
using OnLah.Domain.Common;
using OnLah.Infrastructure.Lta;
using OnLah.IntegrationTests.Common;
using Xunit;

namespace OnLah.IntegrationTests.Lta;

public sealed class LtaTrainAlertClientTests
{
    private const string DisruptedBody = """
        {"odata.metadata":"meta","value":{"Status":2,
        "AffectedSegments":[{"Line":"NSL","Direction":"Both","Stations":"NS1,NS2",
        "FreePublicBus":"","FreeMRTShuttle":"","MRTShuttleDirection":""}],
        "Message":[{"Content":"1710hrs: Train service is delayed.","CreatedDate":"2026-10-17 17:10:00"}]}}
        """;

    private const string NormalBody = """
        {"odata.metadata":"meta","value":{"Status":1,"AffectedSegments":[],"Message":[]}}
        """;

    [Fact]
    public async Task GetAlertsAsync_DisruptedFeed_ReturnsDisruptedWithSegmentDetails()
    {
        var client = CreateClient(DisruptedBody);

        var result = await client.GetAlertsAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(TrainServiceStatus.Disrupted, result.Value!.Status);
        var alert = Assert.Single(result.Value.Alerts);
        Assert.Equal("NSL", alert.Line);
        Assert.Equal("Both", alert.Direction);
        Assert.Equal(["NS1", "NS2"], alert.Stations);
        Assert.Equal("1710hrs: Train service is delayed.", alert.Message);
    }

    [Fact]
    public async Task GetAlertsAsync_DisruptedFeed_ParsesCreatedDateAsSingaporeTime()
    {
        var client = CreateClient(DisruptedBody);

        var result = await client.GetAlertsAsync();

        var expected = new DateTimeOffset(2026, 10, 17, 17, 10, 0, TimeSpan.FromHours(8));
        Assert.Equal(expected, Assert.Single(result.Value!.Alerts).CreatedAt);
    }

    [Theory]
    [InlineData("2026-10-17T09:10:00Z")]
    [InlineData("2026-10-17T17:10:00+08:00")]
    public async Task GetAlertsAsync_CreatedDateWithAnOffset_KeepsTheSameInstant(string createdDate)
    {
        var body = DisruptedBody.Replace("2026-10-17 17:10:00", createdDate);
        var client = CreateClient(body);

        var result = await client.GetAlertsAsync();

        var expected = new DateTimeOffset(2026, 10, 17, 17, 10, 0, TimeSpan.FromHours(8));
        Assert.Equal(expected, Assert.Single(result.Value!.Alerts).CreatedAt);
    }

    [Fact]
    public async Task GetAlertsAsync_UnparseableCreatedDate_LogsAWarning()
    {
        var logger = new RecordingLogger<LtaTrainAlertClient>();
        var body = DisruptedBody.Replace("2026-10-17 17:10:00", "yesterday-ish");
        var client = CreateClient(body, logger: logger);

        var result = await client.GetAlertsAsync();

        Assert.True(result.IsSuccess);
        Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Warning);
    }

    [Fact]
    public async Task GetAlertsAsync_NormalFeed_ReturnsNormalWithNoAlerts()
    {
        var client = CreateClient(NormalBody);

        var result = await client.GetAlertsAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(TrainServiceStatus.Normal, result.Value!.Status);
        Assert.Empty(result.Value.Alerts);
    }

    [Fact]
    public async Task GetAlertsAsync_LtaServerError_ReturnsUnavailable()
    {
        var client = CreateClient(string.Empty, HttpStatusCode.InternalServerError);

        var result = await client.GetAlertsAsync();

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorKind.Unavailable, result.Error.Kind);
    }

    [Fact]
    public async Task GetAlertsAsync_HtmlBodyWithSuccessStatus_ReturnsUnavailable()
    {
        var client = CreateClient("<html><body>Service temporarily unavailable</body></html>");

        var result = await client.GetAlertsAsync();

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorKind.Unavailable, result.Error.Kind);
    }

    [Fact]
    public async Task GetAlertsAsync_NullFeed_ReturnsUnavailable()
    {
        var client = CreateClient("""{"odata.metadata":"meta","value":null}""");

        var result = await client.GetAlertsAsync();

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorKind.Unavailable, result.Error.Kind);
    }

    [Fact]
    public async Task GetAlertsAsync_DisruptedFeedWithoutSegmentsOrMessages_ReturnsDisruptedWithNoAlerts()
    {
        var client = CreateClient("""{"odata.metadata":"meta","value":{"Status":2,"AffectedSegments":null,"Message":null}}""");

        var result = await client.GetAlertsAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(TrainServiceStatus.Disrupted, result.Value!.Status);
        Assert.Empty(result.Value.Alerts);
    }

    [Fact]
    public async Task GetAlertsAsync_SegmentWithoutStations_ReturnsAlertWithNoStations()
    {
        var body = DisruptedBody.Replace("\"Stations\":\"NS1,NS2\"", "\"Stations\":null");
        var client = CreateClient(body);

        var result = await client.GetAlertsAsync();

        Assert.True(result.IsSuccess);
        Assert.Empty(Assert.Single(result.Value!.Alerts).Stations);
    }

    [Fact]
    public async Task GetAlertsAsync_TransportFailure_ReturnsUnavailableAndLogsARequestFailure()
    {
        var logger = new RecordingLogger<LtaTrainAlertClient>();
        var client = CreateThrowingClient(new HttpRequestException("boom"), logger);

        var result = await client.GetAlertsAsync();

        Assert.Equal(ErrorKind.Unavailable, result.Error.Kind);
        Assert.Equal("LTA train alerts request failed", Assert.Single(logger.Entries, e => e.Level == LogLevel.Warning).Message);
    }

    [Fact]
    public async Task GetAlertsAsync_RequestTimesOut_ReturnsUnavailableAndLogsATimeout()
    {
        var logger = new RecordingLogger<LtaTrainAlertClient>();
        var client = CreateThrowingClient(new TaskCanceledException("timed out"), logger);

        var result = await client.GetAlertsAsync();

        Assert.Equal(ErrorKind.Unavailable, result.Error.Kind);
        Assert.Equal("LTA train alerts request timed out", Assert.Single(logger.Entries, e => e.Level == LogLevel.Warning).Message);
    }

    [Fact]
    public async Task GetAlertsAsync_MalformedBody_ReturnsUnavailableAndLogsAMalformedResponse()
    {
        var logger = new RecordingLogger<LtaTrainAlertClient>();
        var client = CreateClient("<html>maintenance</html>", logger: logger);

        var result = await client.GetAlertsAsync();

        Assert.Equal(ErrorKind.Unavailable, result.Error.Kind);
        Assert.Equal("LTA returned a malformed train alerts response", Assert.Single(logger.Entries, e => e.Level == LogLevel.Warning).Message);
    }

    [Fact]
    public async Task GetAlertsAsync_ValidJsonOfTheWrongShape_ReturnsUnavailableAndLogsAMalformedResponse()
    {
        var logger = new RecordingLogger<LtaTrainAlertClient>();
        var client = CreateClient("""{"value":"not an object"}""", logger: logger);

        var result = await client.GetAlertsAsync();

        Assert.Equal(ErrorKind.Unavailable, result.Error.Kind);
        Assert.Equal("LTA returned a malformed train alerts response", Assert.Single(logger.Entries, e => e.Level == LogLevel.Warning).Message);
    }

    [Fact]
    public async Task GetAlertsAsync_CallerCancels_LetsTheCancellationThrough()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var client = CreateThrowingClient(new TaskCanceledException("cancelled", null, cts.Token), new RecordingLogger<LtaTrainAlertClient>());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.GetAlertsAsync(cts.Token));
    }

    [Fact]
    public async Task GetAlertsAsync_UnexpectedException_IsNotHiddenAsUnavailable()
    {
        var client = CreateThrowingClient(new InvalidOperationException("bug"), new RecordingLogger<LtaTrainAlertClient>());

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.GetAlertsAsync());
    }

    private static LtaTrainAlertClient CreateThrowingClient(Exception exception, ILogger<LtaTrainAlertClient> logger)
    {
        var handler = new FakeHttpMessageHandler(_ => Task.FromException<HttpResponseMessage>(exception));
        var options = Options.Create(new LtaOptions { AccountKey = "test-account-key", BaseUrl = "https://lta.test/" });
        return new LtaTrainAlertClient(new HttpClient(handler), options, logger);
    }

    private static LtaTrainAlertClient CreateClient(
        string body,
        HttpStatusCode status = HttpStatusCode.OK,
        ILogger<LtaTrainAlertClient>? logger = null)
    {
        var handler = new FakeHttpMessageHandler(_ => Task.FromResult(new HttpResponseMessage(status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        }));
        var options = Options.Create(new LtaOptions { AccountKey = "test-account-key", BaseUrl = "https://lta.test/" });
        return new LtaTrainAlertClient(new HttpClient(handler), options, logger ?? NullLogger<LtaTrainAlertClient>.Instance);
    }
}
