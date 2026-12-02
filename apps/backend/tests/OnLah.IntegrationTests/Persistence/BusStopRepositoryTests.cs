using Microsoft.Extensions.DependencyInjection;
using OnLah.Domain.BusStops;
using OnLah.Domain.Common;
using OnLah.IntegrationTests.Common;
using Xunit;

namespace OnLah.IntegrationTests.Persistence;

public sealed class BusStopRepositoryTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task GetWithinAsync_StopsAroundTheBox_ReturnsOnlyThoseInsideIt()
    {
        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IBusStopRepository>();
        await repository.ReplaceAllAsync(
        [
            BusStop.Create("10001", "Rd", "Inside", 1.3920, 103.8950),
            BusStop.Create("10002", "Rd", "Inside, north-east", 1.3949, 103.8979),
            BusStop.Create("10003", "Rd", "North of the box", 1.4100, 103.8950),
            BusStop.Create("10004", "Rd", "East of the box", 1.3920, 103.9200),
            BusStop.Create("10005", "Rd", "Elsewhere", 1.2000, 103.7000),
        ]);
        var bounds = GeoBounds.Around(new GeoPoint(1.3920, 103.8950), 500);

        var found = await repository.GetWithinAsync(bounds);

        Assert.Equal(["10001", "10002"], found.Select(s => s.BusStopCode).Order());
    }

    [Fact]
    public async Task GetWithinAsync_NothingInTheBox_ReturnsEmpty()
    {
        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IBusStopRepository>();
        await repository.ReplaceAllAsync([BusStop.Create("10005", "Rd", "Elsewhere", 1.2000, 103.7000)]);

        var found = await repository.GetWithinAsync(GeoBounds.Around(new GeoPoint(1.3920, 103.8950), 500));

        Assert.Empty(found);
    }
}
