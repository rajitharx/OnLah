using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnLah.Application.Common.Interfaces;
using OnLah.Application.TrainAlerts;
using OnLah.Domain.Common;

namespace OnLah.Infrastructure.Lta;

internal sealed partial class LtaTrainAlertClient : ILtaTrainAlertClient
{
    // LTA's feed Status is 2 when the service is disrupted.
    private const int DisruptedStatus = 2;

    private readonly HttpClient _httpClient;
    private readonly ILogger<LtaTrainAlertClient> _logger;

    public LtaTrainAlertClient(HttpClient httpClient, IOptions<LtaOptions> options, ILogger<LtaTrainAlertClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _httpClient.ConfigureForLta(options.Value);
    }

    public async Task<Result<TrainAlertsResult>> GetAlertsAsync(CancellationToken cancellationToken = default)
    {
        LogFetchingAlerts();
        try
        {
            return await FetchAsync(cancellationToken);
        }
        catch (Exception ex) when (Classify(ex, cancellationToken) is { } failure)
        {
            LogFailure(failure, ex);
            return Unavailable();
        }
    }

    private async Task<Result<TrainAlertsResult>> FetchAsync(CancellationToken cancellationToken)
    {
        var response = await _httpClient.GetAsync("ltaodataservice/TrainServiceAlerts", cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            LogLtaStatusError(response.StatusCode);
            return Unavailable();
        }

        var raw = await response.Content.ReadFromJsonAsync<LtaTrainAlertResponse>(cancellationToken: cancellationToken);
        return raw?.Value is null ? Unavailable() : Map(raw.Value);
    }

    private enum FailureKind { Request, Timeout, MalformedResponse }

    // The one place that decides what counts as an expected failure and what it is. Anything else, and a caller's own
    // cancellation, is not an LTA outage, so it keeps propagating.
    private static FailureKind? Classify(Exception ex, CancellationToken cancellationToken) => ex switch
    {
        HttpRequestException => FailureKind.Request,
        TaskCanceledException when !cancellationToken.IsCancellationRequested => FailureKind.Timeout,
        JsonException => FailureKind.MalformedResponse,
        _ => null,
    };

    private void LogFailure(FailureKind failure, Exception ex)
    {
        switch (failure)
        {
            case FailureKind.Request:
                LogRequestFailed(ex);
                break;
            case FailureKind.Timeout:
                LogTimeout(ex);
                break;
            case FailureKind.MalformedResponse:
                LogMalformedResponse(ex);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(failure), failure, "No log message for this failure kind.");
        }
    }

    private static DomainError Unavailable() => DomainError.Unavailable("TrainAlerts");

    private TrainAlertsResult Map(LtaTrainAlertFeed feed)
    {
        if (feed.Status != DisruptedStatus)
            return new TrainAlertsResult(TrainServiceStatus.Normal, []);

        var message = feed.Message is { Count: > 0 } messages ? messages[0] : null;
        var createdAt = ParseCreatedDate(message?.CreatedDate);
        var alerts = (feed.AffectedSegments ?? [])
            .Select(s => new TrainAlertDetail(
                s.Line,
                s.Direction,
                (s.Stations ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                message?.Content ?? string.Empty,
                createdAt))
            .ToList();
        return new TrainAlertsResult(TrainServiceStatus.Disrupted, alerts);
    }

    private DateTimeOffset ParseCreatedDate(string? raw)
    {
        if (LtaTimestamp.TryParse(raw, out var created))
            return created;

        LogCreatedDateUnparseable();
        return DateTimeOffset.MinValue;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Fetching train service alerts")]
    private partial void LogFetchingAlerts();

    [LoggerMessage(Level = LogLevel.Warning, Message = "LTA returned {StatusCode} for train alerts")]
    private partial void LogLtaStatusError(HttpStatusCode statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "LTA train alerts request failed")]
    private partial void LogRequestFailed(Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "LTA sent a train alert with no usable created date")]
    private partial void LogCreatedDateUnparseable();

    [LoggerMessage(Level = LogLevel.Warning, Message = "LTA train alerts request timed out")]
    private partial void LogTimeout(Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "LTA returned a malformed train alerts response")]
    private partial void LogMalformedResponse(Exception exception);
}
