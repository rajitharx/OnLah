using FluentValidation;

namespace OnLah.Api.Endpoints.BusStops;

internal sealed record SearchBusStopsRequest(string Query);

internal sealed class SearchBusStopsValidator : AbstractValidator<SearchBusStopsRequest>
{
    public SearchBusStopsValidator()
    {
        RuleFor(x => x.Query)
            .NotEmpty().WithMessage("Query is required.")
            .MinimumLength(2).WithMessage("Query must be at least 2 characters.")
            .MaximumLength(50).WithMessage("Query must be 50 characters or fewer.");
    }
}
