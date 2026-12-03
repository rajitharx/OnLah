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
        CrowdLevel.StandingAvailable => "SDA",
        CrowdLevel.LimitedStanding => "LSD",
        _ => "SEA",
    };

    public static string TypeCode(BusType type) => type switch
    {
        BusType.DoubleDeck => "DD",
        BusType.Bendy => "BD",
        _ => "SD",
    };
}
