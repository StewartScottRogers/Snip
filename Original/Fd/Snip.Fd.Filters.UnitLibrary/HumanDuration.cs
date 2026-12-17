using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Fd.Filters;

/// <summary>
/// Reads a duration as fd's <c>--changed-within</c> and <c>--changed-before</c> do: one or more
/// whole numbers each followed by a unit, spaces allowed between and around them (<c>2d</c>,
/// <c>1 day</c>, <c>1w 2d</c>, <c>1h30min</c>). Units are case-sensitive; a month is 30.44 days and a
/// year 365.25 days.
/// </summary>
public static class HumanDuration
{
    private static readonly Dictionary<string, decimal> SecondsByUnit = BuildUnits();

    /// <summary>Reads <paramref name="text"/> as a duration.</summary>
    /// <param name="text">The text as given.</param>
    /// <param name="duration">The duration, or <see cref="TimeSpan.Zero"/>.</param>
    /// <returns>Whether <paramref name="text"/> is a valid duration that fits a <see cref="TimeSpan"/>.</returns>
    public static bool TryParse(string text, out TimeSpan duration)
    {
        duration = TimeSpan.Zero;
        Match match = DurationPattern.Match(text);
        if (!match.Success)
        {
            return false;
        }

        decimal seconds = 0m;
        for (int index = 0; index < match.Groups[1].Captures.Count; index++)
        {
            if (!TryAddComponent(match.Groups[1].Captures[index].Value, match.Groups[2].Captures[index].Value, ref seconds))
            {
                return false;
            }
        }

        duration = TimeSpan.FromTicks((long)(seconds * TimeSpan.TicksPerSecond));
        return true;
    }

    private static bool TryAddComponent(string number, string unit, ref decimal seconds)
    {
        const decimal MaximumSeconds = long.MaxValue / TimeSpan.TicksPerSecond;
        if (!SecondsByUnit.TryGetValue(unit, out decimal unitSeconds)
            || !decimal.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out decimal count)
            || count > MaximumSeconds)
        {
            return false;
        }

        seconds += count * unitSeconds;
        return seconds <= MaximumSeconds;
    }

    private static Dictionary<string, decimal> BuildUnits()
    {
        Dictionary<string, decimal> units = new(StringComparer.Ordinal);
        AddUnit(units, 0.000_000_001m, "nanos", "nsec", "ns");
        AddUnit(units, 0.000_001m, "usec", "us");
        AddUnit(units, 0.001m, "millis", "msec", "ms");
        AddUnit(units, 1m, "seconds", "second", "secs", "sec", "s");
        AddUnit(units, 60m, "minutes", "minute", "mins", "min", "m");
        AddUnit(units, 3_600m, "hours", "hour", "hrs", "hr", "h");
        AddUnit(units, 86_400m, "days", "day", "d");
        AddUnit(units, 604_800m, "weeks", "week", "wks", "wk", "w");
        AddUnit(units, 2_630_016m, "months", "month");
        AddUnit(units, 31_557_600m, "years", "year", "yrs", "yr", "y");
        return units;
    }

    private static void AddUnit(Dictionary<string, decimal> units, decimal seconds, params string[] names)
    {
        foreach (string name in names)
        {
            units.Add(name, seconds);
        }
    }

    private static readonly Regex DurationPattern = new("^\\s*(?:([0-9]+)\\s*([a-zA-Z]+)\\s*)+$", RegexOptions.CultureInvariant);
}
