namespace OnLah.Api.Extensions;

internal sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public bool Enabled { get; init; }
    public bool LogClientIp { get; init; }
    public int PermitLimit { get; init; } = 120;
    public int WindowSeconds { get; init; } = 60;
}
