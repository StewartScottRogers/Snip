using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.TimeParse;

/// <summary>
/// pytimeparse 1.1.10's <c>parse</c> (<c>pytimeparse/__init__.py</c>: <c>from .timeparse import timeparse as
/// parse</c>), translated from <c>pytimeparse/timeparse.py</c>, which agate 1.14.2's <c>TimeDelta.cast</c> calls.
/// Only the default <c>granularity="seconds"</c> is ported: agate never passes another.
/// </summary>
/// <remarks>
/// .NET's <see cref="Regex"/> stands in for Python's <c>re</c> (ADR-0088). Before matching, the text is folded
/// so that ASCII-only patterns behave as Python's Unicode ones: every decimal digit (Unicode category Nd, astral
/// ones included) becomes its ASCII digit, as <c>\d</c>, <c>int()</c>, <c>Decimal()</c> and <c>float()</c> read
/// them by value; and the letters <c>re.I</c> matches to a unit's ASCII letter (A to Z, U+0130 and U+0131 to
/// <c>i</c>, U+212A to <c>k</c>, U+017F to <c>s</c>) become that lower-case letter. Python's <c>\s</c> is
/// <c>str.isspace()</c>, which adds U+001C to U+001F to .NET's <c>\s</c>.
/// </remarks>
public static class PyTimeParse
{
    /// <summary>Python's <c>\s</c> on a <c>str</c>: .NET's <c>\s</c> plus U+001C to U+001F.</summary>
    private const string Space = @"[\s\x1c-\x1f]";

    /// <summary><c>SIGN</c>, timeparse.py line 37.</summary>
    private const string Sign = "(?<sign>[+-])?";

    /// <summary><c>WEEKS</c>, timeparse.py line 40.</summary>
    private const string Weeks = "(?<weeks>[0-9.]+)" + Space + "*(?:w|wks?|weeks?)";

    /// <summary><c>DAYS</c>, timeparse.py line 41.</summary>
    private const string Days = "(?<days>[0-9.]+)" + Space + "*(?:d|dys?|days?)";

    /// <summary><c>HOURS</c>, timeparse.py line 42.</summary>
    private const string Hours = "(?<hours>[0-9.]+)" + Space + "*(?:h|hrs?|hours?)";

    /// <summary><c>MINS</c>, timeparse.py line 43.</summary>
    private const string Mins = "(?<mins>[0-9.]+)" + Space + "*(?:m|(mins?)|(minutes?))";

    /// <summary><c>SECS</c>, timeparse.py line 44.</summary>
    private const string Secs = "(?<secs>[0-9.]+)" + Space + "*(?:s|secs?|seconds?)";

    /// <summary><c>SEPARATORS</c>, timeparse.py line 45.</summary>
    private const string Separators = "[,/]";

    /// <summary><c>SECCLOCK</c>, timeparse.py line 46.</summary>
    private const string SecClock = @":(?<secs>[0-9]{2}(?:\.[0-9]+)?)";

    /// <summary><c>MINCLOCK</c>, timeparse.py line 47.</summary>
    private const string MinClock = @"(?<mins>[0-9]{1,2}):(?<secs>[0-9]{2}(?:\.[0-9]+)?)";

    /// <summary><c>HOURCLOCK</c>, timeparse.py line 48.</summary>
    private const string HourClock = @"(?<hours>[0-9]+):(?<mins>[0-9]{2}):(?<secs>[0-9]{2}(?:\.[0-9]+)?)";

    /// <summary><c>DAYCLOCK</c>, timeparse.py lines 49 to 51.</summary>
    private const string DayClock = @"(?<days>[0-9]+)[:-](?<hours>[0-9]{2}):(?<mins>[0-9]{2}):(?<secs>[0-9]{2}(?:\.[0-9]+)?)";

    /// <summary>The named groups in the order <c>match.groupdict()</c> lists them, as <c>MULTIPLIERS</c> does.</summary>
    private static readonly string[] GroupNames = ["weeks", "days", "hours", "mins", "secs"];

    /// <summary><c>COMPILED_SIGN</c>, timeparse.py line 78 (<c>re.S</c>).</summary>
    private static readonly Regex CompiledSign = new(
        @"\A" + Space + "*" + Sign + Space + "*(?<unsigned>.*)$",
        RegexOptions.Singleline | RegexOptions.CultureInvariant);

    /// <summary><c>COMPILED_TIMEFORMATS</c>, timeparse.py lines 56 to 81, in order.</summary>
    private static readonly Regex[] CompiledTimeFormats =
    [
        Compile(OptSep(Weeks) + Space + "*" + OptSep(Days) + Space + "*" + OptSep(Hours) + Space + "*" + OptSep(Mins) + Space + "*" + Opt(Secs)),
        Compile(MinClock),
        Compile(OptSep(Weeks) + Space + "*" + OptSep(Days) + Space + "*" + HourClock),
        Compile(DayClock),
        Compile(SecClock),
    ];

    /// <summary>
    /// Ports <c>timeparse(sval)</c>, timeparse.py lines 125 to 218: the seconds a time expression such as
    /// <c>1:24</c>, <c>32m</c> or <c>- 4 days 5 hours</c> stands for, or <see langword="null"/> (None) when no
    /// time format matches it.
    /// </summary>
    /// <param name="sval">The text to parse.</param>
    /// <returns>The seconds, as a Python <c>int</c> or <c>float</c>, or <see langword="null"/>.</returns>
    /// <exception cref="Csv.PythonException"><c>decimal.Overflow</c> when a fractional field's seconds pass the
    /// default decimal context's <c>Emax</c>.</exception>
    public static PyTimeParseSeconds? Parse(string sval)
    {
        ArgumentNullException.ThrowIfNull(sval);
        Match match = CompiledSign.Match(FoldForPatterns(sval));
        int sign = match.Groups["sign"].Value == "-" ? -1 : 1;
        string unsigned = match.Groups["unsigned"].Value;
        foreach (Regex timefmt in CompiledTimeFormats)
        {
            PyTimeParseSeconds? seconds = TryTimeFormat(timefmt, unsigned, sign);
            if (seconds is not null)
            {
                return seconds;
            }
        }

        return null;
    }

    /// <summary>
    /// One pass of the loop at timeparse.py lines 168 to 217: the seconds when <paramref name="timefmt"/> matches
    /// more than whitespace and every field converts, otherwise <see langword="null"/> to try the next format.
    /// </summary>
    private static PyTimeParseSeconds? TryTimeFormat(Regex timefmt, string sval, int sign)
    {
        Match match = timefmt.Match(sval);
        if (!match.Success || PythonStrings.Strip(match.Value).Length == 0)
        {
            return null;
        }

        string?[] mdict = Array.ConvertAll(GroupNames, name => match.Groups[name].Success ? match.Groups[name].Value : null);
        return PyTimeParseSums.Sum(sign, mdict);
    }

    /// <summary><c>OPT</c>, timeparse.py line 53.</summary>
    private static string Opt(string x) => "(?:" + x + ")?";

    /// <summary><c>OPTSEP</c>, timeparse.py line 54.</summary>
    private static string OptSep(string x) => "(?:" + x + Space + "*(?:" + Separators + Space + "*)?)?";

    /// <summary>One entry of <c>COMPILED_TIMEFORMATS</c>, timeparse.py line 80: <c>re.compile(r"\s*" + timefmt + r"\s*$", re.I)</c>.</summary>
    private static Regex Compile(string timefmt) =>
        new(@"\A" + Space + "*" + timefmt + Space + "*$", RegexOptions.CultureInvariant);

    /// <summary>
    /// Folds every decimal digit to its ASCII digit and every letter <c>re.I</c> matches to an ASCII unit letter
    /// to that lower-case letter, so the ASCII patterns match what Python's Unicode ones match.
    /// </summary>
    internal static string FoldForPatterns(string text)
    {
        StringBuilder folded = new(text.Length);
        foreach (Rune rune in text.EnumerateRunes())
        {
            if (Rune.GetUnicodeCategory(rune) == UnicodeCategory.DecimalDigitNumber)
            {
                folded.Append((char)('0' + (int)Rune.GetNumericValue(rune)));
            }
            else
            {
                folded.Append(FoldLetter(rune));
            }
        }

        return folded.ToString();
    }

    /// <summary>The ASCII lower-case letter <c>re.I</c> matches <paramref name="rune"/> to, or the rune itself.</summary>
    private static string FoldLetter(Rune rune) => rune.Value switch
    {
        >= 'A' and <= 'Z' => ((char)(rune.Value + ('a' - 'A'))).ToString(),
        0x0130 or 0x0131 => "i",
        0x212A => "k",
        0x017F => "s",
        _ => rune.ToString(),
    };
}
