namespace OnLah.Application.BusArrivals;

public sealed record ArrivalTiming(
    DateTimeOffset EstimatedArrival,
    CrowdLevel Load,
    bool IsWheelchairAccessible,
    BusType Type,
    bool IsMonitored,
    bool IsLastBus,
    string? DestinationCode = null
);
