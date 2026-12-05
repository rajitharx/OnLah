using FluentValidation;

namespace OnLah.Api.Endpoints.BusStops;

internal sealed record GetNearbyStopsRequest(double Lat, double Lng, double RadiusMeters);

internal sealed class GetNearbyStopsValidator : AbstractValidator<GetNearbyStopsRequest>
{
    public GetNearbyStopsValidator()
    {
        RuleFor(x => x.Lat).InclusiveBetween(-90, 90).WithMessage("Latitude must be between -90 and 90.");
        RuleFor(x => x.Lng).InclusiveBetween(-180, 180).WithMessage("Longitude must be between -180 and 180.");
        RuleFor(x => x.RadiusMeters).GreaterThan(0).LessThanOrEqualTo(5000)
            .WithMessage("Radius must be between 1 and 5000 metres.");
    }
}
