using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnLah.Application.Common.Interfaces;
using OnLah.Domain.BusStops;

namespace OnLah.Infrastructure.Lta;

internal sealed partial class LtaBusStopClient : ILtaBusStopClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<LtaBusStopClient> _logger;

    public LtaBusStopClient(HttpClient httpClient, IOptions<LtaOptions> options, ILogger<LtaBusStopClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _httpClient.ConfigureForLta(options.Value);
    }

    public async IAsyncEnumerable<BusStop> GetAllStopsAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var item in LtaPaging.ReadAllAsync<LtaBusStopItem>(FetchPageAsync, cancellationToken))
            yield return BusStop.Create(item.BusStopCode, item.RoadName, item.Description, item.Latitude, item.Longitude);
    }

    private async Task<IReadOnlyList<LtaBusStopItem>> FetchPageAsync(int skip, CancellationToken cancellationToken)
    {
        LogFetchingPage(skip);
        var response = await _httpClient.GetAsync($"ltaodataservice/BusStops?$skip={skip}", cancellationToken);
        response.EnsureSuccessStatusCode();
        var raw = await response.Content.ReadFromJsonAsync<LtaBusStopPageResponse>(cancellationToken: cancellationToken);
        return raw?.Value ?? [];
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Fetching bus stops page at skip={Skip}")]
    private partial void LogFetchingPage(int skip);
}
