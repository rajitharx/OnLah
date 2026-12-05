using FluentValidation;

namespace OnLah.Api.Endpoints.BusArrivals;

internal sealed record GetBusArrivalsRequest(string StopCode);

internal sealed class GetBusArrivalsValidator : AbstractValidator<GetBusArrivalsRequest>
{
    public GetBusArrivalsValidator()
    {
        RuleFor(x => x.StopCode)
            .NotEmpty()
            .MatchStopCodeFormat("StopCode");
    }
}
