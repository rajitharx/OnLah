namespace OnLah.Application.Common;

/// <summary>
/// LTA publishes some service numbers in lowercase ("10e") and most in uppercase, so a lookup tries the number as
/// given first and then its uppercase form.
/// </summary>
internal static class ServiceNumberLookup
{
    internal static async Task<(IReadOnlyList<T> Items, string ServiceNo)> LoadAsync<T>(
        string serviceNo,
        Func<string, Task<IReadOnlyList<T>>> load)
    {
        var items = await load(serviceNo);
        var uppercase = serviceNo.ToUpperInvariant();
        if (items.Count > 0 || uppercase == serviceNo)
            return (items, serviceNo);

        var fallback = await load(uppercase);
        return fallback.Count > 0 ? (fallback, uppercase) : (items, serviceNo);
    }
}
