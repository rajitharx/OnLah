using NSubstitute;
using OnLah.Application.BusArrivals;
using OnLah.Application.Common.Interfaces;
using OnLah.Application.TrainAlerts;
using OnLah.Domain.Common;
using OnLah.Infrastructure.Lta;
using Xunit;

namespace OnLah.IntegrationTests.Lta;

public sealed class PerCallLtaClientsTests
{
    [Fact]
    public async Task GetArrivalsAsync_EachCall_ResolvesAFreshInnerClient()
    {
        var resolved = 0;
        var inner = Substitute.For<ILtaBusClient>();
        inner.GetArrivalsAsync("01012", Arg.Any<CancellationToken>())
            .Returns(Result.Success<IReadOnlyList<BusArrival>>([]));
        var sut = new PerCallLtaBusClient(() =>
        {
            resolved++;
            return inner;
        });

        await sut.GetArrivalsAsync("01012");
        var second = await sut.GetArrivalsAsync("01012");

        Assert.Equal(2, resolved);
        Assert.True(second.IsSuccess);
    }

    [Fact]
    public async Task GetArrivalsAsync_InnerFails_ReturnsTheFailureUnchanged()
    {
        var inner = Substitute.For<ILtaBusClient>();
        inner.GetArrivalsAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<IReadOnlyList<BusArrival>>(DomainError.Unavailable("BusArrival")));
        var sut = new PerCallLtaBusClient(() => inner);

        var result = await sut.GetArrivalsAsync("01012");

        Assert.Equal(ErrorKind.Unavailable, result.Error.Kind);
    }

    [Fact]
    public async Task GetAlertsAsync_EachCall_ResolvesAFreshInnerClient()
    {
        var resolved = 0;
        var inner = Substitute.For<ILtaTrainAlertClient>();
        inner.GetAlertsAsync(Arg.Any<CancellationToken>())
            .Returns(Result.Success(new TrainAlertsResult(TrainServiceStatus.Normal, [])));
        var sut = new PerCallLtaTrainAlertClient(() =>
        {
            resolved++;
            return inner;
        });

        await sut.GetAlertsAsync();
        var second = await sut.GetAlertsAsync();

        Assert.Equal(2, resolved);
        Assert.True(second.IsSuccess);
    }

    [Fact]
    public async Task GetAlertsAsync_InnerFails_ReturnsTheFailureUnchanged()
    {
        var inner = Substitute.For<ILtaTrainAlertClient>();
        inner.GetAlertsAsync(Arg.Any<CancellationToken>())
            .Returns(Result.Failure<TrainAlertsResult>(DomainError.Unavailable("TrainAlerts")));
        var sut = new PerCallLtaTrainAlertClient(() => inner);

        var result = await sut.GetAlertsAsync();

        Assert.Equal(ErrorKind.Unavailable, result.Error.Kind);
    }
}
