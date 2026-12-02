namespace OnLah.Application.Common;

/// <summary>LTA publishes bus times as four digits, HHMM on a 24-hour clock. Anything else, including "-", is no time.</summary>
internal static class HhmmTime
{
    internal static bool TryParse(string? value, out int minutesSinceMidnight)
    {
        minutesSinceMidnight = 0;
        if (value is not { Length: 4 } || !value.All(char.IsAsciiDigit))
            return false;

        var hour = (value[0] - '0') * 10 + (value[1] - '0');
        var minute = (value[2] - '0') * 10 + (value[3] - '0');
        if (hour > 23 || minute > 59)
            return false;

        minutesSinceMidnight = hour * 60 + minute;
        return true;
    }
}
