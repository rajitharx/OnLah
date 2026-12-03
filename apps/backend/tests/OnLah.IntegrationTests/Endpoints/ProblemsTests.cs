using FluentValidation.Results;
using OnLah.Api.Endpoints;
using OnLah.Domain.Common;
using Xunit;

namespace OnLah.IntegrationTests.Endpoints;

public sealed class ProblemsTests
{
    [Fact]
    public void Invalid_SeveralErrors_Is422WithTheMessagesJoined()
    {
        var validation = new ValidationResult([new ValidationFailure("A", "First problem."), new ValidationFailure("B", "Second problem.")]);

        var problem = Problems.Invalid(validation);

        Assert.Equal(422, problem.StatusCode);
        Assert.Equal("First problem.; Second problem.", problem.ProblemDetails.Detail);
    }

    [Theory]
    [InlineData(ErrorKind.NotFound, 404)]
    [InlineData(ErrorKind.Unavailable, 502)]
    [InlineData(ErrorKind.Failure, 500)]
    [InlineData(ErrorKind.Conflict, 500)]
    public void FromUseCase_ErrorKind_MapsToTheStatusWithTheErrorDescription(ErrorKind kind, int status)
    {
        var problem = Problems.FromUseCase(new DomainError("Some.Code", "Something happened.", kind));

        Assert.Equal(status, problem.StatusCode);
        Assert.Equal("Something happened.", problem.ProblemDetails.Detail);
    }
}
