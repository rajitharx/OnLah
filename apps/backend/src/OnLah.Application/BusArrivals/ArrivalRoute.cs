namespace OnLah.Application.BusArrivals;

// DestinationCode is the last stop of the direction and matches ArrivalTiming.DestinationCode of the buses running it.
public sealed record ArrivalRoute(string Origin, string Destination, string DestinationCode);
