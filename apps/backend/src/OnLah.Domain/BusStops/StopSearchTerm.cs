namespace OnLah.Domain.BusStops;

/// <summary>
/// One searched word. The repository puts it into a regular expression unescaped, so the constructor refuses
/// anything but lowercase letters and digits. It is a class, not a record, so a <c>with</c> copy cannot skip that check.
/// </summary>
public sealed class StopSearchTerm
{
    public StopSearchTerm(string text, IReadOnlyList<string> alternates)
    {
        if (!IsWord(text))
            throw new ArgumentException("Text must be one or more lowercase letters or digits.", nameof(text));

        if (!alternates.All(IsWord))
            throw new ArgumentException("Alternates must each be one or more lowercase letters or digits.", nameof(alternates));

        Text = text;
        Alternates = alternates.ToArray();
    }

    public string Text { get; }

    public IReadOnlyList<string> Alternates { get; }

    public bool IsDigits => Text.All(char.IsAsciiDigit);

    private static bool IsWord(string value) =>
        value.Length > 0 && value.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c));
}
