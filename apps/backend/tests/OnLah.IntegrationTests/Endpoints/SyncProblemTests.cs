using OnLah.Api.Endpoints;
using OnLah.Domain.Common;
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
}
