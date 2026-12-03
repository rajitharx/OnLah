namespace OnLah.Infrastructure.Lta;

internal static class LtaHttpClientSetup
{
    private const string AccountKeyHeader = "AccountKey";

    /// <summary>
    /// Points an HttpClient at LTA: base address, timeout and the account key header. Run it once, in the client's
    /// constructor, before the first request: HttpClient refuses a new address or timeout after it has sent one.
    /// </summary>
    internal static void ConfigureForLta(this HttpClient client, LtaOptions options)
    {
        client.BaseAddress = new Uri(options.BaseUrl);
        client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        client.DefaultRequestHeaders.Remove(AccountKeyHeader);
        client.DefaultRequestHeaders.Add(AccountKeyHeader, options.AccountKey);
    }
}
