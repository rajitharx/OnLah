namespace OnLah.Domain.BusStops;

/// <summary>A stop search split into words. Each word carries the other spellings that should also match it.</summary>
public sealed record StopSearchQuery(IReadOnlyList<StopSearchTerm> Terms);
