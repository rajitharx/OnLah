using System.Text.RegularExpressions;
using OnLah.Domain.BusStops;

namespace OnLah.Application.BusStops;

/// <summary>
/// Splits typed search text into words. LTA abbreviates most place and road words ("Bt" for "Bukit") but spells a few
/// out, so each word carries the other spelling that should also match. <see cref="StopSearchTerm"/> checks that every
/// word is lowercase letters and digits only, because the repository puts it into a regular expression unescaped.
/// </summary>
internal static partial class StopSearchParser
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
