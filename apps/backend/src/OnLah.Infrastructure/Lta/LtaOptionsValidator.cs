using Microsoft.Extensions.Options;

namespace OnLah.Infrastructure.Lta;

internal sealed class LtaOptionsValidator : IValidateOptions<LtaOptions>
{
    public ValidateOptionsResult Validate(string? name, LtaOptions options)
    {
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.AccountKey))
            failures.Add("Lta:AccountKey is not configured. Set it with dotnet user-secrets or an environment variable.");

        if (!IsHttpUrl(options.BaseUrl))
            failures.Add("Lta:BaseUrl must be an http or https URL, for example https://datamall2.mytransport.sg.");

        if (options.TimeoutSeconds <= 0)
            failures.Add("Lta:TimeoutSeconds must be greater than 0.");

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static bool IsHttpUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}
