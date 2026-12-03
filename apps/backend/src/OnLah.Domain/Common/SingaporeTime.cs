namespace OnLah.Domain.Common;

/// <summary>
/// Singapore has no daylight saving, so a fixed +08:00 offset is enough and avoids a tz database in the container.
/// </summary>
public static class SingaporeTime
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(8);

    public static DateTimeOffset ToLocal(DateTimeOffset instant) => instant.ToOffset(Offset);
}
