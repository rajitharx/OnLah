using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Logging;
using OnLah.Api.Endpoints;
using OnLah.Domain.Common;
using OnLah.IntegrationTests.Common;
using Xunit;

namespace OnLah.IntegrationTests.Endpoints;

public sealed class SyncProblemTests
{
    [Fact]
    public void From_Conflict_Is409WithTheConflictDescription()
    {
        var problem = SyncProblem.From(DomainError.Conflict("BusStopSync", "A bus stop sync is already running."));

        Assert.Equal(409, problem.StatusCode);
        Assert.Equal("A bus stop sync is already running.", problem.ProblemDetails.Detail);
    }

    [Fact]
    public void From_Unavailable_Is502SayingStoredDataWasKept()
    {
        var problem = SyncProblem.From(DomainError.Unavailable("BusStopSync"));

        Assert.Equal(502, problem.StatusCode);
        Assert.Contains("Stored data was kept", problem.ProblemDetails.Detail);
    }

    [Theory]
    [InlineData(ErrorKind.Failure)]
    [InlineData(ErrorKind.NotFound)]
    [InlineData(ErrorKind.Validation)]
    public void From_AnyOtherKind_Is500WithItsOwnDescriptionAndNoBlameOnLta(ErrorKind kind)
    {
        var problem = SyncProblem.From(new DomainError("Sync.Other", "The sync could not run.", kind));

        Assert.Equal(500, problem.StatusCode);
        Assert.Equal("The sync could not run.", problem.ProblemDetails.Detail);
    }

    [Fact]
    public async Task RunAsync_SyncSucceeds_ReturnsOkWithTheMappedResponse()
    {
        var logger = new RecordingLogger<SyncProblemTests>();

        var result = await SyncProblem.RunAsync(() => Task.FromResult(Result.Success(42)), count => $"{count} rows", logger, "Bus stop sync");

        var ok = Assert.IsType<Ok<string>>(result.Result);
        Assert.Equal("42 rows", ok.Value);
        Assert.Empty(logger.Entries);
    }

    [Fact]
    public async Task RunAsync_SyncReturnsAFailure_ReturnsTheProblemForThatError()
    {
        var logger = new RecordingLogger<SyncProblemTests>();

        var result = await SyncProblem.RunAsync(
            () => Task.FromResult(Result.Failure<int>(DomainError.Conflict("BusStopSync", "Already running."))),
            count => count, logger, "Bus stop sync");

        var problem = Assert.IsType<ProblemHttpResult>(result.Result);
        Assert.Equal(409, problem.StatusCode);
        Assert.Equal("Already running.", problem.ProblemDetails.Detail);
    }

    [Fact]
    public async Task RunAsync_SyncThrows_Returns502NamingTheSyncWithoutTheExceptionAndLogsTheError()
    {
        var logger = new RecordingLogger<SyncProblemTests>();

        var result = await SyncProblem.RunAsync<int, int>(
            () => throw new InvalidOperationException("secret connection detail"), count => count, logger, "Bus network sync");

        var problem = Assert.IsType<ProblemHttpResult>(result.Result);
        Assert.Equal(502, problem.StatusCode);
        Assert.Equal("Bus network sync failed. Check server logs for details.", problem.ProblemDetails.Detail);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Contains("Bus network sync", entry.Message);
    }

    [Fact]
    public async Task RunAsync_SyncIsCancelled_LetsTheCancellationThrough()
    {
        var logger = new RecordingLogger<SyncProblemTests>();

        await Assert.ThrowsAsync<OperationCanceledException>(() => SyncProblem.RunAsync<int, int>(
            () => throw new OperationCanceledException(), count => count, logger, "Bus stop sync"));
    }
}
