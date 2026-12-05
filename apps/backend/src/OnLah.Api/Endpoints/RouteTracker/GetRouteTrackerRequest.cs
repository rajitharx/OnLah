using FluentValidation;

namespace OnLah.Api.Endpoints.RouteTracker;

internal sealed record GetRouteTrackerRequest(string BusStopCode, string ServiceNo, int? Direction, string? DestinationCode = null);

internal sealed class GetRouteTrackerValidator : AbstractValidator<GetRouteTrackerRequest>
{
    public GetRouteTrackerValidator()
    {
        RuleFor(x => x.BusStopCode)
            .NotEmpty()
            .MatchStopCodeFormat("BusStopCode");

        RuleFor(x => x.ServiceNo)
            .BeServiceNumber();

        RuleFor(x => x.Direction)
            .InclusiveBetween(1, 2).When(x => x.Direction is not null)
            .WithMessage("Direction must be 1 or 2.");

        RuleFor(x => x.DestinationCode)
            .MatchStopCodeFormat("DestinationCode").When(x => x.DestinationCode is not null);
    }
}
