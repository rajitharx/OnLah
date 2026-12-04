using Microsoft.Extensions.Options;

namespace OnLah.Api.Extensions;

internal static class ClientIpDiagnosticsExtensions
{
    // Runs before UseForwardedHeaders so it sees the raw headers and the proxy's own address.
    internal static WebApplication UseClientIpDiagnostics(this WebApplication app)
    {
        if (!app.Services.GetRequiredService<IOptions<RateLimitingOptions>>().Value.LogClientIp)
            return app;

        var diagnostics = new ClientIpDiagnostics(app.Services.GetRequiredService<ILogger<ClientIpDiagnostics>>());
        app.Use(diagnostics.InvokeAsync);
        return app;
    }
}
