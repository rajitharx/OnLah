namespace OnLah.Infrastructure.Lta;

internal static class LtaHttpClientSetup
{
    private const string AccountKeyHeader = "AccountKey";

    /// <summary>Points an HttpClient at LTA: base address, timeout and the account key header.</summary>
    internal static void ConfigureForLta(this HttpClient client, LtaOptions options)
    {
        client.BaseAddress = new Uri(options.BaseUrl);
        client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        client.DefaultRequestHeaders.Remove(AccountKeyHeader);
        client.DefaultRequestHeaders.Add(AccountKeyHeader, options.AccountKey);
    }
}
