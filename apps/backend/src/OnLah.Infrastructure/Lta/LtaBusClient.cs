using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnLah.Application.BusArrivals;
using OnLah.Application.Common.Interfaces;
using OnLah.Domain.Common;

namespace OnLah.Infrastructure.Lta;

internal sealed partial class LtaBusClient : ILtaBusClient, ILtaLiveArrivalClient
{
    private const int MaxLoggedCodeLength = 20;

    private readonly HttpClient _httpClient;
    private readonly ILogger<LtaBusClient> _logger;

    public LtaBusClient(HttpClient httpClient, IOptions<LtaOptions> options, ILogger<LtaBusClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _httpClient.ConfigureForLta(options.Value);
    }

    public async Task<Result<IReadOnlyList<BusArrival>>> GetArrivalsAsync(
        string stopCode,
        CancellationToken cancellationToken = default)
    {
        var fetched = await FetchServicesAsync(stopCode, cancellationToken);
        if (fetched.IsFailure)
            return fetched.Error;

        return fetched.Value!.Select(Map).ToList();
    }

    private async Task<Result<IReadOnlyList<LtaArrivingService>>> FetchServicesAsync(
        string stopCode,
        CancellationToken cancellationToken)
    {
        LogFetchingArrivals(stopCode);

        try
        {
            var response = await _httpClient.GetAsync(
                $"ltaodataservice/v3/BusArrival?BusStopCode={Uri.EscapeDataString(stopCode)}",
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                LogLtaStatusError(response.StatusCode, stopCode);
                return DomainError.Unavailable("BusArrival");
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            // An empty body means no service information, which the app shows as an advisory.
            if (string.IsNullOrWhiteSpace(body))
                return new List<LtaArrivingService>();

            return ParseServices(body);
        }
        catch (HttpRequestException ex)
        {
            LogLtaRequestFailed(ex, stopCode);
            return DomainError.Unavailable("BusArrival");
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            LogLtaTimeout(ex, stopCode);
            return DomainError.Unavailable("BusArrival");
        }
        catch (JsonException ex)
        {
            LogLtaMalformedResponse(ex, stopCode);
            return DomainError.Unavailable("BusArrival");
        }
    }

    private static List<LtaArrivingService> ParseServices(string body)
    {
        var raw = JsonSerializer.Deserialize<LtaBusArrivalResponse>(body, JsonSerializerOptions.Web);
        return (raw?.Services ?? []).ToList();
    }

    private BusArrival Map(LtaArrivingService s) => new(
        s.ServiceNo,
        s.Operator,
        MapTiming(s.NextBus),
        MapTiming(s.NextBus2),
        MapTiming(s.NextBus3)
    );

    private ArrivalTiming? MapTiming(LtaArrivalTiming? timing)
    {
        var bus = ParseBus(timing);
        if (bus is null)
            return null;

        return new ArrivalTiming(
            bus.EstimatedArrival,
            bus.Load,
            bus.IsWheelchairAccessible,
            bus.Type,
            bus.IsMonitored,
            IsLastBus: false,
            DestinationCode: bus.DestinationCode);
    }

    /// <summary>The fields both bus arrivals and live arrivals read from one LTA bus slot.</summary>
    private sealed record ParsedBus(
        LtaArrivalTiming Raw,
        DateTimeOffset EstimatedArrival,
        CrowdLevel Load,
        bool IsWheelchairAccessible,
        BusType Type,
        bool IsMonitored,
        string? DestinationCode);

    private ParsedBus? ParseBus(LtaArrivalTiming? timing)
    {
        if (timing is null || !TryParseArrival(timing.EstimatedArrival, out var estimatedArrival))
            return null;

        return new ParsedBus(
            timing,
            estimatedArrival,
            MapLoad(timing.Load),
            timing.Feature == "WAB",
            MapType(timing.Type),
            timing.Monitored == 1,
            string.IsNullOrEmpty(timing.DestinationCode) ? null : timing.DestinationCode);
    }

    // LTA sends an empty string for a bus slot it has no estimate for.
    private static bool TryParseArrival(string? raw, out DateTimeOffset arrival) =>
        LtaTimestamp.TryParse(raw, out arrival);

    // The contract has no "unknown" crowd level or bus type, so an unrecognised code keeps its old fallback.
    // Warning about it means a new LTA code shows up in the logs instead of passing as the best case.
    private CrowdLevel MapLoad(string? load)
    {
        if (LtaCodes.TryParseLoad(load, out var level))
            return level;

        LogUnknownCode("Load", Printable(load), nameof(CrowdLevel.SeatsAvailable));
        return CrowdLevel.SeatsAvailable;
    }

    private BusType MapType(string? type)
    {
        if (LtaCodes.TryParseType(type, out var busType))
            return busType;

        LogUnknownCode("Type", Printable(type), nameof(BusType.SingleDeck));
        return BusType.SingleDeck;
    }

    // The code comes from LTA, so keep only characters a real code uses and cut it short before it reaches a log line.
    private static string Printable(string? code)
    {
        var text = code ?? string.Empty;
        var shortened = text.Length > MaxLoggedCodeLength ? text[..MaxLoggedCodeLength] : text;
        return new string(shortened.Select(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.' ? c : '?').ToArray());
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "LTA sent an unknown {Field} code '{Code}', treating it as {Fallback}")]
    private partial void LogUnknownCode(string field, string code, string fallback);

    [LoggerMessage(Level = LogLevel.Information, Message = "Fetching bus arrivals for stop {StopCode}")]
    private partial void LogFetchingArrivals(string stopCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "LTA returned {StatusCode} for stop {StopCode}")]
    private partial void LogLtaStatusError(HttpStatusCode statusCode, string stopCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "LTA request failed for stop {StopCode}")]
    private partial void LogLtaRequestFailed(Exception exception, string stopCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "LTA request timed out for stop {StopCode}")]
    private partial void LogLtaTimeout(Exception exception, string stopCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "LTA returned a malformed response for stop {StopCode}")]
    private partial void LogLtaMalformedResponse(Exception exception, string stopCode);
}
