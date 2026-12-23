using System.Text;

namespace Snip.Csvkit.In2csv.Xls;

/// <summary>
/// Which number formats show a date: xlrd 2.0.2's standard format codes (<c>std_format_code_types</c>) and its reading
/// of a format string (<c>is_date_format_string</c>), both in <c>formatting.py</c>.
/// </summary>
internal static class XlsNumberFormats
{
    private const string DateCharacters = "ymdhsYMDHS";
    private const string DigitCharacters = "0#?";
    private const string SkippedCharacters = "$-+/(): ";
    private const string EscapeCharacters = "\\_*";

    private static readonly (int First, int Last, bool IsDate)[] StandardRanges =
    [
        (0, 13, false), (14, 22, true), (27, 36, true), (37, 44, false), (45, 47, true), (48, 49, false),
        (50, 58, true), (59, 62, false), (67, 70, false), (71, 81, true),
    ];

    private static readonly HashSet<string> NumberFormats = new(StringComparer.Ordinal) { "0.00E+00", "##0.0E+0", "General", "GENERAL", "general", "@" };

    /// <summary>Gets the standard format codes, each with whether it shows a date.</summary>
    public static IReadOnlyDictionary<int, bool> Standard { get; } = StandardRanges
        .SelectMany(range => Enumerable.Range(range.First, range.Last - range.First + 1).Select(code => (code, range.IsDate)))
        .ToDictionary(entry => entry.code, entry => entry.IsDate);

    /// <summary>
    /// <c>is_date_format_string</c>: outside quoted text, escaped characters and square brackets, the format holds more
    /// of the letters <c>ymdhs</c> than of the digits <c>0#?</c>.
    /// </summary>
    /// <param name="format">The format string.</param>
    /// <returns>Whether it shows a date.</returns>
    public static bool IsDate(string format)
    {
        string reduced = WithoutBrackets(WithoutLiterals(format));
        return !NumberFormats.Contains(reduced) && reduced.Count(DateCharacters.Contains) > reduced.Count(DigitCharacters.Contains);
    }

    private static string WithoutLiterals(string format)
    {
        StringBuilder reduced = new();
        for (int index = 0; index < format.Length; index++)
        {
            char character = format[index];
            if (character == '"')
            {
                int close = format.IndexOf('"', index + 1);
                index = close < 0 ? format.Length : close;
            }
            else if (EscapeCharacters.Contains(character))
            {
                index++;
            }
            else if (!SkippedCharacters.Contains(character))
            {
                reduced.Append(character);
            }
        }

        return reduced.ToString();
    }

    /// <summary><c>re.sub(r'\[[^]]*\]', '', text)</c>.</summary>
    private static string WithoutBrackets(string text)
    {
        StringBuilder kept = new();
        int position = 0;
        while (text.IndexOf('[', position) is int open and >= 0 && text.IndexOf(']', open) is int close and >= 0)
        {
            kept.Append(text, position, open - position);
            position = close + 1;
        }

        return kept.Append(text, position, text.Length - position).ToString();
    }
}
