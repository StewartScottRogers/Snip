using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Miller.Formats.Yaml.Output;

/// <summary>
/// Tells the texts mlr's YAML library reads as a timestamp (<c>parseTimestamp</c> in <c>resolve.go</c> of
/// <c>go.yaml.in/yaml/v3</c> 3.0.6, Apache-2.0): what Go's <c>time.Parse</c> accepts for a date, a date and time
/// with a zone after a <c>T</c>, or a date and time without one after spaces.
/// </summary>
internal static class YamlTimestampText
{
    // Go takes a comma for the point of a fraction, any number of spaces, and an offset of up to 24 hours and 60 minutes.
    private static readonly Regex Pattern = new(
        """
        \A(?<year>[0-9]{4})-(?<month>0?[1-9]|1[0-2])-(?<day>[0-9]{1,2})
        (?:
          [Tt](?:[01]?[0-9]|2[0-3])(?::[0-5]?[0-9]){2}(?:[.,][0-9]+)?(?:Z|[+-](?:[01][0-9]|2[0-4]):(?:[0-5][0-9]|60))
          |[ ]+(?:[01]?[0-9]|2[0-3])(?::[0-5]?[0-9]){2}(?:[.,][0-9]+)?
        )?\z
        """,
        RegexOptions.CultureInvariant | RegexOptions.IgnorePatternWhitespace);

    /// <summary>Tells whether a text reads as a timestamp.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> for a timestamp whose day the month has.</returns>
    public static bool IsMatch(string text)
    {
        Match match = Pattern.Match(text);
        if (!match.Success)
        {
            return false;
        }

        int day = NumberIn(match, "day");

        // The Gregorian calendar repeats every 400 years, and DaysInMonth refuses the year 0.
        int year = 2000 + (NumberIn(match, "year") % 400);
        return day >= 1 && day <= DateTime.DaysInMonth(year, NumberIn(match, "month"));
    }

    private static int NumberIn(Match match, string group) => int.Parse(match.Groups[group].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture);
}
