using System.Collections.Concurrent;
using System.Globalization;
using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.IsoDate;

/// <summary>isodate 0.7.2's <c>isodates.py</c>: <c>build_date_regexps</c> and <c>parse_date</c>.</summary>
public static class IsoDates
{
    private const int MinimumYearDigits = 3;
    private const int MaximumYearDigits = 9;

    /// <summary>Ports <c>DATE_REGEX_CACHE</c> (<c>isodates.py</c> line 16), keyed by year digits and expansion.</summary>
    private static readonly ConcurrentDictionary<(int YearDigits, bool Expanded), Regex[]> DateRegexCache = new();

    /// <summary>
    /// Ports <c>parse_date</c> (<c>isodates.py</c> lines 119-193): the first of
    /// <c>build_date_regexps</c>'s patterns that matches the whole string gives a calendar, week,
    /// ordinal, month, year or century date, the first day of its period when it is incomplete.
    /// </summary>
    /// <param name="datestring">The ISO 8601 date.</param>
    /// <param name="yeardigits">The digits in a year, 3 to 9; any but 4 makes the date expanded.</param>
    /// <param name="expanded">Whether the year carries a <c>+</c> or <c>-</c> sign.</param>
    /// <param name="defaultmonth">The month an incomplete date takes.</param>
    /// <param name="defaultday">The day an incomplete date takes.</param>
    /// <returns>The date.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="yeardigits"/> is outside 3 to 9.</exception>
    /// <exception cref="Iso8601Error">No pattern matches.</exception>
    /// <exception cref="PythonException">
    /// <c>ValueError</c> when <c>date()</c> refuses a part, <c>OverflowError</c> when week or ordinal
    /// arithmetic leaves years 1 to 9999.
    /// </exception>
    public static PythonDate ParseDate(string datestring, int yeardigits = 4, bool expanded = false, int defaultmonth = 1, int defaultday = 1)
    {
        ArgumentNullException.ThrowIfNull(datestring);
        ArgumentOutOfRangeException.ThrowIfLessThan(yeardigits, MinimumYearDigits);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(yeardigits, MaximumYearDigits);
        foreach (Regex pattern in BuildDateRegexps(yeardigits, expanded || yeardigits != 4))
        {
            Match match = pattern.Match(datestring);
            if (match.Success)
            {
                return new PythonDate(BuildDate(match, defaultmonth, defaultday));
            }
        }

        throw new Iso8601Error("Unrecognised ISO 8601 date format: " + PythonText.Repr(datestring));
    }

    /// <summary>The body of <c>parse_date</c>'s loop once a pattern matches (lines 160-192).</summary>
    private static DateOnly BuildDate(Match match, int defaultmonth, int defaultday)
    {
        int sign = match.Groups["sign"].Value == "-" ? -1 : 1;
        if (match.Groups.ContainsKey("century"))
        {
            return PythonDateTimeArguments.CheckDate(sign * ((Number(match, "century") * 100) + 1), defaultmonth, defaultday);
        }

        if (!match.Groups.ContainsKey("month"))
        {
            return BuildWeekOrOrdinalDate(match, sign, defaultmonth, defaultday);
        }

        long day = match.Groups.ContainsKey("day") ? Number(match, "day") : defaultday;
        long month = Number(match, "month");
        return PythonDateTimeArguments.CheckDate(sign * Number(match, "year"), month == 0 ? defaultmonth : month, day);
    }

    /// <summary>The week, ordinal and year dates of <c>parse_date</c> (lines 168-184).</summary>
    private static DateOnly BuildWeekOrOrdinalDate(Match match, int sign, int defaultmonth, int defaultday)
    {
        DateOnly ret = PythonDateTimeArguments.CheckDate(sign * Number(match, "year"), 1, 1);
        if (match.Groups.ContainsKey("week"))
        {
            DateTime first = ret.ToDateTime(TimeOnly.MinValue);
            int isoWeek = ISOWeek.GetWeekOfYear(first);
            int isoWeekday = ((int)first.DayOfWeek + 6) % 7 + 1;
            long days = match.Groups.ContainsKey("day") ? Number(match, "day") : 1;
            long weeks = Number(match, "week") - (isoWeek == 1 ? 1 : 0);
            return PythonDateTimeArguments.AddDays(ret, (weeks * 7) - isoWeekday + days);
        }

        return match.Groups.ContainsKey("day")
            ? PythonDateTimeArguments.AddDays(ret, Number(match, "day") - 1)
            : PythonDateTimeArguments.CheckDate(ret.Year, defaultmonth, defaultday);
    }

    /// <summary>Ports <c>int(groups[name])</c> for a group of ASCII digits.</summary>
    private static long Number(Match match, string name) => long.Parse(match.Groups[name].Value, CultureInfo.InvariantCulture);

    /// <summary>
    /// Ports <c>build_date_regexps</c> (<c>isodates.py</c> lines 23-116): complete, week, ordinal,
    /// reduced week, month, year and century dates, extended then basic, in the order
    /// <c>parse_date</c> tries them, each with <c>{sign}</c> signs and <c>{yeardigits}</c> year digits.
    /// </summary>
    private static Regex[] BuildDateRegexps(int yeardigits, bool expanded) =>
        DateRegexCache.GetOrAdd((yeardigits, expanded), static key =>
        {
            string year = string.Create(CultureInfo.InvariantCulture, $"(?<sign>[+-]){{{(key.Expanded ? 1 : 0)}}}(?<year>[0-9]{{{key.YearDigits}}})");
            string century = string.Create(CultureInfo.InvariantCulture, $"(?<sign>[+-]){{{(key.Expanded ? 1 : 0)}}}(?<century>[0-9]{{{key.YearDigits - 2}}})");
            return
            [
                AddRe(year + "-(?<month>[0-9]{2})-(?<day>[0-9]{2})"),
                AddRe(year + "(?<month>[0-9]{2})(?<day>[0-9]{2})"),
                AddRe(year + "-W(?<week>[0-9]{2})-(?<day>[0-9]{1})"),
                AddRe(year + "W(?<week>[0-9]{2})(?<day>[0-9]{1})"),
                AddRe(year + "-(?<day>[0-9]{3})"),
                AddRe(year + "(?<day>[0-9]{3})"),
                AddRe(year + "-W(?<week>[0-9]{2})"),
                AddRe(year + "W(?<week>[0-9]{2})"),
                AddRe(year + "-(?<month>[0-9]{2})"),
                AddRe(year + "(?<month>[0-9]{2})"),
                AddRe(year),
                AddRe(century),
            ];
        });

    /// <summary>Ports <c>add_re</c>: <c>\A</c>, the pattern, then Python's <c>\Z</c> (.NET's <c>\z</c>).</summary>
    private static Regex AddRe(string pattern) => new(@"\A" + pattern + @"\z", RegexOptions.CultureInvariant);
}
