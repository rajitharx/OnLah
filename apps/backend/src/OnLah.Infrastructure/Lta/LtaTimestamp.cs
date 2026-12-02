using System.Globalization;

namespace OnLah.Infrastructure.Lta;

/// <summary>
/// LTA sends some timestamps with an offset and some without ("2026-10-17 17:10:00"). One without an offset is
/// Singapore time, never the server's zone, so a container running in UTC reads the same instant as a laptop.
/// </summary>
internal static class LtaTimestamp
{
    private static readonly TimeSpan Singapore = TimeSpan.FromHours(8);

    internal static bool TryParse(string? raw, out DateTimeOffset value)
    {
        value = default;
        if (!DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed))
            return false;

        if (parsed.Kind != DateTimeKind.Unspecified)
            return DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out value);

        value = new DateTimeOffset(parsed, Singapore);
        return true;
    }
}
