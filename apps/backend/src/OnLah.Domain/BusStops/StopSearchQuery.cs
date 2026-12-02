using System.Text.RegularExpressions;

namespace OnLah.Domain.BusStops;

/// <summary>
/// A stop search split into words. LTA abbreviates most place and road words ("Bt" for "Bukit") but spells a few out,
/// so each word carries the other spelling that should also match.
/// </summary>
public sealed partial record StopSearchQuery(IReadOnlyList<StopSearchTerm> Terms)
{
    private static readonly Dictionary<string, string[]> OtherSpellings = BothWays(
        ("bukit", "bt"), ("road", "rd"), ("street", "st"), ("avenue", "ave"), ("station", "stn"),
        ("interchange", "int"), ("block", "blk"), ("opposite", "opp"), ("after", "aft"), ("before", "bef"),
        ("jalan", "jln"), ("lorong", "lor"), ("tanjong", "tg"), ("upper", "upp"), ("drive", "dr"),
        ("crescent", "cres"), ("centre", "ctr"), ("central", "ctrl"), ("school", "sch"), ("primary", "pr"),
        ("secondary", "sec"), ("industrial", "ind"), ("place", "pl"), ("terminal", "ter"), ("complex", "cplx"));

    public static StopSearchQuery Parse(string text) =>
        new(WordSeparator().Split(text.ToLowerInvariant())
            .Where(word => word.Length > 0)
            .Select(word => new StopSearchTerm(word, OtherSpellings.GetValueOrDefault(word, [])))
            .ToList());

    private static Dictionary<string, string[]> BothWays(params (string Full, string Short)[] pairs) =>
        pairs.SelectMany(p => new[] { (Word: p.Full, Other: p.Short), (Word: p.Short, Other: p.Full) })
            .ToDictionary(p => p.Word, p => new[] { p.Other });

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex WordSeparator();
}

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
