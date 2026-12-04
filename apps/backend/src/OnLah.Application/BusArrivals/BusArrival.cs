namespace OnLah.Application.BusArrivals;

public sealed record BusArrival(
    string ServiceNo,
    string Operator,
    ArrivalTiming? NextBus,
    ArrivalTiming? NextBus2,
    ArrivalTiming? NextBus3
)
{
    // Where the service starts and ends, one entry per direction that calls at the stop.
    public IReadOnlyList<ArrivalRoute> Routes { get; init; } = [];
}
