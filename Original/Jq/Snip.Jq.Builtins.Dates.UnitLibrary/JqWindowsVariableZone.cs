using System.Globalization;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// The time zone the Windows C runtime builds from <c>TZ</c>, as measured on the pinned jq-1.8.2 binary (ADR-0230).
/// The runtime reads <c>tzn[+|-]hh[:mm[:ss]][dzn]</c> and refuses nothing: the first three characters are the
/// standard name whatever they are, the hours, minutes and seconds west of UTC follow, and any text left over turns
/// daylight saving time on, its first three characters being the name. So <c>America/New_York</c> is UTC as
/// <c>Ame</c>, and an hour ahead as <c>ric</c> in summer. Daylight saving time is an hour under the United States'
/// rule, wherever the zone is.
/// </summary>
/// <remarks>
/// Not a <see cref="TimeZoneInfo"/>, which holds no seconds and nothing past 14 hours; the runtime takes both.
/// </remarks>
internal sealed class JqWindowsVariableZone : JqWindowsZone
{
    private const int NameLength = 3;

    private const int SecondsPerHour = 3600;

    /// <summary>The first year the runtime starts daylight saving time in March and ends it in November.</summary>
    private const int FirstYearOfTheMarchRule = 2007;

    private readonly int secondsWest;
    private readonly bool hasDaylightTime;

    private JqWindowsVariableZone(string standardName, int secondsWest, string daylightText)
    {
        StandardName = standardName;
        DaylightName = NameAtStart(daylightText);
        this.secondsWest = secondsWest;
        hasDaylightTime = daylightText.Length > 0;
    }

    /// <inheritdoc/>
    public override string StandardName { get; }

    /// <inheritdoc/>
    public override string DaylightName { get; }

    /// <inheritdoc/>
    public override TimeSpan StandardOffset => TimeSpan.FromSeconds(-(long)secondsWest);

    /// <inheritdoc/>
    public override TimeSpan DaylightOffset => StandardOffset + TimeSpan.FromHours(1);

    /// <summary>Reads the variable as the runtime does.</summary>
    /// <param name="variable">The value of <c>TZ</c>, not empty.</param>
    /// <returns>The zone.</returns>
    public static JqWindowsVariableZone Parse(string variable)
    {
        string standardName = NameAtStart(variable);
        ReadOnlySpan<char> rest = variable.AsSpan(standardName.Length);
        bool isEast = rest.StartsWith('-');
        rest = isEast ? rest[1..] : rest;
        int seconds = unchecked(LeadingInteger(rest) * SecondsPerHour);
        rest = rest.TrimStart("+0123456789");
        seconds = unchecked(seconds + (ReadAfterColon(ref rest) * 60));
        seconds = unchecked(seconds + ReadAfterColon(ref rest));
        return new JqWindowsVariableZone(standardName, isEast ? unchecked(-seconds) : seconds, rest.ToString());
    }

    /// <inheritdoc/>
    public override (TimeSpan Offset, bool IsDaylightSaving) At(long universalSeconds)
    {
        return hasDaylightTime && IsInDaylightTime(universalSeconds - secondsWest)
            ? (DaylightOffset, true)
            : (StandardOffset, false);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The runtime reads the local time as standard time, then takes an hour off when that instant is in daylight saving
    /// time. So a time in the hour clocks skip in March is an hour earlier, and one in the hour they repeat in
    /// November is the second one.
    /// </remarks>
    public override long UniversalSecondsOfWallClock(long wallSeconds)
    {
        long universalSeconds = wallSeconds + secondsWest;
        return At(universalSeconds).IsDaylightSaving ? universalSeconds - SecondsPerHour : universalSeconds;
    }

    /// <summary>The name at the start of a text, with U+FFFD for what is not ASCII (a byte that is not UTF-8 in jq's output).</summary>
    private static string NameAtStart(string text) =>
        string.Concat(text.Take(NameLength).Select(character => char.IsAscii(character) ? character : '\uFFFD'));

    /// <summary>Reads a colon and the number after it, when a colon comes next; a sign or a blank before the number counts but stays unread.</summary>
    private static int ReadAfterColon(ref ReadOnlySpan<char> text)
    {
        if (!text.StartsWith(':'))
        {
            return 0;
        }

        int value = LeadingInteger(text[1..]);
        text = text[1..].TrimStart("0123456789");
        return value;
    }

    /// <summary>C's <c>atol</c>: blanks, a sign and digits, kept within a 32-bit integer; 0 when there are none.</summary>
    private static int LeadingInteger(ReadOnlySpan<char> text)
    {
        text = text.TrimStart(" \t\n\v\f\r");
        bool isNegative = text.StartsWith('-');
        ReadOnlySpan<char> unsigned = isNegative || text.StartsWith('+') ? text[1..] : text;
        int digits = unsigned.IndexOfAnyExceptInRange('0', '9');
        ReadOnlySpan<char> number = digits < 0 ? unsigned : unsigned[..digits];
        double value = number.IsEmpty ? 0 : double.Parse(number, NumberStyles.None, CultureInfo.InvariantCulture);
        return (int)Math.Clamp(isNegative ? -value : value, int.MinValue, int.MaxValue);
    }

    /// <summary>
    /// Whether a time is in daylight saving time: from 2:00 on the second Sunday of March to 1:00 on the first Sunday of
    /// November, both in standard time, and before 2007 from the first Sunday of April to the last of October.
    /// </summary>
    /// <param name="standardSeconds">Seconds since 1970-01-01T00:00:00 in the zone's standard time.</param>
    private static bool IsInDaylightTime(long standardSeconds)
    {
        long year = JqCalendar.CivilFromDays(JqCalendar.FloorDivide(standardSeconds, JqCalendar.SecondsPerDay)).Year;
        bool isMarchRule = year >= FirstYearOfTheMarchRule;
        long firstDay = isMarchRule ? SundayOnOrAfter(year, 3, 8) : SundayOnOrAfter(year, 4, 1);
        long lastDay = isMarchRule ? SundayOnOrAfter(year, 11, 1) : SundayOnOrAfter(year, 10, 25);
        return standardSeconds >= (firstDay * JqCalendar.SecondsPerDay) + (2 * SecondsPerHour)
            && standardSeconds < (lastDay * JqCalendar.SecondsPerDay) + SecondsPerHour;
    }

    private static long SundayOnOrAfter(long year, int month, int day)
    {
        long days = JqCalendar.DaysFromCivil(year, month, day);
        return days + ((7 - JqCalendar.DayOfWeek(days)) % 7);
    }
}
