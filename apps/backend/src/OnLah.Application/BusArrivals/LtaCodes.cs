namespace OnLah.Application.BusArrivals;

/// <summary>
/// The three-letter load codes and two-letter bus type codes LTA uses, in both directions. LTA sends them and the
/// route tracker response repeats them, so they are defined once here.
/// </summary>
public static class LtaCodes
{
    public static bool TryParseLoad(string? code, out CrowdLevel load)
    {
        (var known, load) = code switch
        {
            "SEA" => (true, CrowdLevel.SeatsAvailable),
            "SDA" => (true, CrowdLevel.StandingAvailable),
            "LSD" => (true, CrowdLevel.LimitedStanding),
            _ => (false, default(CrowdLevel)),
        };
        return known;
    }

    public static bool TryParseType(string? code, out BusType type)
    {
        (var known, type) = code switch
        {
            "SD" => (true, BusType.SingleDeck),
            "DD" => (true, BusType.DoubleDeck),
            "BD" => (true, BusType.Bendy),
            _ => (false, default(BusType)),
        };
        return known;
    }

    public static string LoadCode(CrowdLevel load) => load switch
    {
        CrowdLevel.SeatsAvailable => "SEA",
        CrowdLevel.StandingAvailable => "SDA",
        CrowdLevel.LimitedStanding => "LSD",
        _ => throw new ArgumentOutOfRangeException(nameof(load), load, "No LTA code for this crowd level."),
    };

    public static string TypeCode(BusType type) => type switch
    {
        BusType.SingleDeck => "SD",
        BusType.DoubleDeck => "DD",
        BusType.Bendy => "BD",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "No LTA code for this bus type."),
    };
}
