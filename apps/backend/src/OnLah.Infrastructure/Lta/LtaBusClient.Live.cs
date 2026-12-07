using System.Globalization;
using OnLah.Application.RouteTracker;
using OnLah.Domain.Common;

namespace OnLah.Infrastructure.Lta;

internal sealed partial class LtaBusClient
{
    public async Task<Result<IReadOnlyList<LiveServiceArrival>>> GetLiveArrivalsAsync(
        string stopCode,
        CancellationToken cancellationToken = default)
    {
        var fetched = await FetchServicesAsync(stopCode, cancellationToken);
        if (fetched.IsFailure)
            return fetched.Error;

        return fetched.Value!.Select(MapLive).ToList();
    }

    private LiveServiceArrival MapLive(LtaArrivingService service) => new(
        service.ServiceNo,
        new[] { service.NextBus, service.NextBus2, service.NextBus3 }
            .Select(MapLiveBus)
            .OfType<LiveBus>()
            .ToList());

    private LiveBus? MapLiveBus(LtaArrivalTiming? timing)
    {
        var bus = ParseBus(timing);
        if (bus is null)
            return null;

        return new LiveBus(
            bus.EstimatedArrival,
            bus.IsMonitored,
            bus.IsMonitored ? ParseLocation(bus.Raw.Latitude, bus.Raw.Longitude) : null,
            bus.DestinationCode,
            int.TryParse(bus.Raw.VisitNumber, CultureInfo.InvariantCulture, out var visit) ? visit : null,
            bus.Load,
            bus.IsWheelchairAccessible,
            bus.Type);
    }

    // LTA sends "0.0" for a bus it cannot place, so a fix outside Singapore is treated as no fix.
    private static GeoPoint? ParseLocation(string? latitude, string? longitude)
    {
        if (!double.TryParse(latitude, CultureInfo.InvariantCulture, out var lat)
            || !double.TryParse(longitude, CultureInfo.InvariantCulture, out var lng))
            return null;

        var point = new GeoPoint(lat, lng);
        return point.IsWithinSingapore ? point : null;
    }
}
