using FluentValidation;

namespace OnLah.Api.Endpoints.BusServices;

internal sealed record GetBusServiceRequest(string ServiceNo);

internal sealed class GetBusServiceValidator : AbstractValidator<GetBusServiceRequest>
{
    public GetBusServiceValidator()
    {
        RuleFor(x => x.ServiceNo)
            .BeServiceNumber();
    }
}
