using System.Globalization;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.Types.Strptime;

/// <summary>
/// The locals of CPython 3.14's <c>_strptime</c> (<c>Lib/_strptime.py</c> lines 568-578) and its loop
/// over <c>found_dict</c> (lines 586-712), one method per directive group.
/// </summary>
internal sealed class StrptimeFields
{
    private static readonly Dictionary<string, Action<StrptimeFields, string>> Setters = new(StringComparer.Ordinal)
    {
        ["y"] = (fields, value) => fields.Year = TwoDigitYear(ParseInt(value)),
        ["Y"] = (fields, value) => fields.Year = ParseInt(value),
        ["G"] = (fields, value) => fields.IsoYear = ParseInt(value),
        ["m"] = (fields, value) => fields.Month = ParseInt(value),
        ["B"] = (fields, value) => fields.Month = Index(StrptimeLocaleTime.FullMonths, value),
        ["b"] = (fields, value) => fields.Month = Index(StrptimeLocaleTime.AbbreviatedMonths, value),
        ["d"] = (fields, value) => fields.Day = ParseInt(value),
        ["H"] = (fields, value) => fields.Hour = ParseInt(value),
        ["I"] = (fields, value) => fields.Hour = ParseInt(value),
        ["M"] = (fields, value) => fields.Minute = ParseInt(value),
        ["S"] = (fields, value) => fields.Second = ParseInt(value),
        ["f"] = (fields, value) => fields.Fraction = ParseInt(value.PadRight(6, '0')),
        ["A"] = (fields, value) => fields.Weekday = Index(StrptimeLocaleTime.FullWeekdays, value),
        ["a"] = (fields, value) => fields.Weekday = Index(StrptimeLocaleTime.AbbreviatedWeekdays, value),
        ["w"] = (fields, value) => fields.Weekday = (ParseInt(value) + 6) % 7,
        ["u"] = (fields, value) => fields.Weekday = ParseInt(value) - 1,
        ["j"] = (fields, value) => fields.Julian = ParseInt(value),
        ["U"] = (fields, value) => fields.SetWeekOfYear(ParseInt(value), 6),
        ["W"] = (fields, value) => fields.SetWeekOfYear(ParseInt(value), 0),
        ["V"] = (fields, value) => fields.IsoWeek = ParseInt(value),
        ["z"] = (fields, value) => fields.SetOffset(value),
    };

    /// <summary>Gets or sets <c>year</c>, <see langword="null"/> until a year directive sets it.</summary>
    public int? Year { get; set; }

    /// <summary>Gets or sets <c>iso_year</c>.</summary>
    public int? IsoYear { get; set; }

    /// <summary>Gets or sets <c>month</c>, 1 by default.</summary>
    public int Month { get; set; } = 1;

    /// <summary>Gets or sets <c>day</c>, 1 by default.</summary>
    public int Day { get; set; } = 1;

    /// <summary>Gets or sets <c>hour</c>.</summary>
    public int Hour { get; set; }

    /// <summary>Gets or sets <c>minute</c>.</summary>
    public int Minute { get; set; }

    /// <summary>Gets or sets <c>second</c>.</summary>
    public int Second { get; set; }

    /// <summary>Gets or sets <c>fraction</c>, in microseconds.</summary>
    public int Fraction { get; set; }

    /// <summary>Gets or sets <c>tz</c>: -1, or the index of the <c>timezone</c> set <c>%Z</c> matched.</summary>
    public int Tz { get; set; } = -1;

    /// <summary>Gets or sets <c>gmtoff</c>, in seconds, <see langword="null"/> without <c>%z</c>.</summary>
    public int? GmtOffset { get; set; }

    /// <summary>Gets or sets <c>gmtoff_fraction</c>, in microseconds, signed as <c>gmtoff</c>.</summary>
    public int GmtOffsetFraction { get; set; }

    /// <summary>Gets or sets <c>iso_week</c>.</summary>
    public int? IsoWeek { get; set; }

    /// <summary>Gets or sets <c>week_of_year</c>.</summary>
    public int? WeekOfYear { get; set; }

    /// <summary>Gets or sets <c>week_of_year_start</c>: 6 for <c>%U</c> (Sunday), 0 for <c>%W</c> (Monday).</summary>
    public int? WeekOfYearStart { get; set; }

    /// <summary>Gets or sets <c>weekday</c>, Monday 0.</summary>
    public int? Weekday { get; set; }

    /// <summary>Gets or sets <c>julian</c>, the day of the year.</summary>
    public int? Julian { get; set; }

    /// <summary>
    /// Ports one turn of the <c>for group_key in found_dict.keys()</c> loop.
    /// </summary>
    /// <param name="groupKey">The group's name.</param>
    /// <param name="found">Every group's matched text, by name.</param>
    /// <param name="localeTime">The locale, for <c>%p</c> and <c>%Z</c>.</param>
    public void Set(string groupKey, IReadOnlyDictionary<string, string> found, StrptimeLocaleTime localeTime)
    {
        if (Setters.TryGetValue(groupKey, out Action<StrptimeFields, string>? setter))
        {
            setter(this, found[groupKey]);
        }

        if (groupKey == "I")
        {
            Hour = TwelveHourClock(Hour, PythonStringsLower(found.GetValueOrDefault("p", string.Empty)));
        }
        else if (groupKey == "Z")
        {
            SetZone(PythonStringsLower(found["Z"]), localeTime);
        }
    }

    /// <summary>
    /// Ports Python's <c>int(s)</c> for the text a directive matched: surrounding whitespace allowed,
    /// then decimal digits of any script (<c>\d</c> matches them all).
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>Its value.</returns>
    /// <exception cref="PythonException"><c>invalid literal for int() with base 10</c>.</exception>
    public static int ParseInt(string text)
    {
        string digits = Values.PythonStrings.Strip(text);
        int value = 0;
        foreach (char digit in digits)
        {
            int digitValue = CharUnicodeInfo.GetDecimalDigitValue(digit);
            if (digitValue < 0)
            {
                throw new PythonException("ValueError", "invalid literal for int() with base 10: " + PythonText.Repr(text));
            }

            value = (value * 10) + digitValue;
        }

        return value;
    }

    private static string PythonStringsLower(string text) => Values.PythonStrings.Lower(text);

    /// <summary>Ports <c>list.index(value.lower())</c> over a locale name list.</summary>
    private static int Index(IReadOnlyList<string> names, string value)
    {
        int index = names.ToList().IndexOf(PythonStringsLower(value));
        return index >= 0 ? index : throw new PythonException("ValueError", "list.index(x): x not in list");
    }

    /// <summary>Ports the <c>%y</c> branch: 00-68 is 2000-2068, 69-99 is 1969-1999 (no <c>%C</c> in the C locale).</summary>
    private static int TwoDigitYear(int year) => year <= 68 ? year + 2000 : year + 1900;

    /// <summary>Ports the <c>%I</c> branch: 12 AM is hour 0, and PM adds 12 except to 12 PM.</summary>
    private static int TwelveHourClock(int hour, string ampm)
    {
        if (ampm.Length == 0 || ampm == StrptimeLocaleTime.AmPm[0])
        {
            return hour == 12 ? 0 : hour;
        }

        return hour == 12 ? hour : hour + 12;
    }

    /// <summary>Ports the <c>U</c>, <c>W</c> branch.</summary>
    private void SetWeekOfYear(int week, int start)
    {
        WeekOfYear = week;
        WeekOfYearStart = start;
    }

    /// <summary>
    /// Ports the <c>z</c> branch: <c>Z</c> is UTC; otherwise the colons are dropped (refusing a second
    /// colon without the first), and hours, minutes, seconds and the fraction are read by position.
    /// </summary>
    private void SetOffset(string matched)
    {
        if (matched == "Z")
        {
            GmtOffset = 0;
            return;
        }

        string z = WithoutColons(matched);
        int hours = ParseInt(z[1..3]);
        int minutes = ParseInt(z[3..5]);
        string secondsText = Slice(z, 5, 7);
        int seconds = secondsText.Length == 0 ? 0 : ParseInt(secondsText);
        int sign = z[0] == '-' ? -1 : 1;
        GmtOffset = sign * ((hours * 60 * 60) + (minutes * 60) + seconds);
        GmtOffsetFraction = sign * ParseInt(Slice(z, 8, z.Length).PadRight(6, '0'));
    }

    /// <summary>Ports <c>if z[3] == ':'</c> and its <c>Inconsistent use of :</c> check.</summary>
    private static string WithoutColons(string matched)
    {
        if (matched[3] != ':')
        {
            return matched;
        }

        string z = matched[..3] + matched[4..];
        if (z.Length > 5 && z[5] != ':')
        {
            throw new PythonException("ValueError", "Inconsistent use of : in " + matched);
        }

        return z.Length > 5 ? z[..5] + z[6..] : z;
    }

    /// <summary>Ports Python's <c>s[start:end]</c>, which clamps to the string.</summary>
    private static string Slice(string text, int start, int end) =>
        start >= text.Length ? string.Empty : text[start..Math.Min(end, text.Length)];

    /// <summary>
    /// Ports the <c>Z</c> branch: the index of the <c>timezone</c> set holding the name, unless the
    /// standard and daylight names are equal with daylight time on and the name is not UTC or GMT.
    /// </summary>
    private void SetZone(string foundZone, StrptimeLocaleTime localeTime)
    {
        IReadOnlyList<string>[] zones = [localeTime.NoSavingZones, localeTime.SavingZones];
        for (int value = 0; value < zones.Length; value++)
        {
            if (zones[value].Contains(foundZone))
            {
                Tz = IsAmbiguous(foundZone, localeTime) ? Tz : value;
                return;
            }
        }
    }

    /// <summary>
    /// Ports <c>time.tzname[0] == time.tzname[1] and time.daylight and found_zone not in ("utc", "gmt")</c>.
    /// </summary>
    private static bool IsAmbiguous(string foundZone, StrptimeLocaleTime localeTime) =>
        localeTime.StandardName == localeTime.DaylightName && localeTime.Daylight && foundZone != "utc" && foundZone != "gmt";
}
