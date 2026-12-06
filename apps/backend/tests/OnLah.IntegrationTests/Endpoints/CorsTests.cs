using System.Net;
using Xunit;
using OnLah.IntegrationTests.Common;

namespace OnLah.IntegrationTests.Endpoints;

public sealed class CorsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Theory]
    [InlineData("http://localhost:5173")]
    [InlineData("http://127.0.0.1:5173")]
    public async Task Preflight_WebBoardOrigin_AllowsOrigin(string origin)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/bus-arrivals?stopCode=01012");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");

        var response = await client.SendAsync(request);

        Assert.Equal(origin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task Preflight_UnlistedOrigin_DoesNotAllowOrigin()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/bus-arrivals?stopCode=01012");
        request.Headers.Add("Origin", "https://example.com");
        request.Headers.Add("Access-Control-Request-Method", "GET");

        var response = await client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("DELETE")]
    public async Task Preflight_WebBoardOriginAsksForAWriteMethod_DoesNotListIt(string method)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/admin/bus-stops/sync");
        request.Headers.Add("Origin", "http://localhost:5173");
        request.Headers.Add("Access-Control-Request-Method", method);

        var response = await client.SendAsync(request);

        // The preflight answer lists only GET, so the browser blocks the real request.
        Assert.Equal("GET", string.Join(",", response.Headers.GetValues("Access-Control-Allow-Methods")));
    }
}
