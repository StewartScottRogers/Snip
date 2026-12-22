using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Csvkit.Sql.Functions.DateTime;

/// <summary>
/// Reads the texts <c>lang_datefunc.html</c> section 2 allows: <c>YYYY-MM-DD</c>, <c>HH:MM[:SS[.SSS]]</c> with an
/// optional <c>Z</c> or <c>[+-]HH:MM</c>, and both together. Observed from sqlite3 3.50.4 where the page is silent: a
/// <c>-</c> may precede the year; any run of white space and <c>T</c> (upper case) separates date and time, or nothing
/// at all; white space may surround the time zone; the hour may be 24, the zone's at most 14; a fraction counts up to .999.
/// </summary>
internal static class SqlTimeText
{
    private const string Time =
        @"(?<hour>[0-9]{2}):(?<minute>[0-9]{2})(?::(?<second>[0-9]{2})(?<fraction>\.[0-9]+)?)?" +
        @"[ \t\n\v\f\r]*(?:(?<zulu>[zZ])|(?<zoneSign>[+-])(?<zoneHour>[0-9]{2}):(?<zoneMinute>[0-9]{2}))?[ \t\n\v\f\r]*\z";

    private const double LargestFraction = 0.999;

    private static readonly Regex TimeAlone = new(@"\A" + Time, RegexOptions.CultureInvariant);

    private static readonly Regex DateAndTime = new(
        @"\A(?<yearSign>-)?(?<year>[0-9]{4})-(?<month>[0-9]{2})-(?<day>[0-9]{2})[ \t\n\v\f\rT]*(?:\z|" + Time + ")",
        RegexOptions.CultureInvariant);

    /// <summary>Reads a time alone; its date is 2000-01-01, as section 2 says.</summary>
    /// <returns>The value, or null when the text is not a time.</returns>
    internal static SqlTimeValue? ReadTime(string text)
    {
        Match match = TimeAlone.Match(text);
        return match.Success ? ReadParts(match, 2000, 1, 1, isTimeAlone: true) : null;
    }

    /// <summary>Reads a date with an optional time.</summary>
    /// <returns>The value, or null when the text is not a date.</returns>
    internal static SqlTimeValue? ReadDate(string text)
    {
        Match match = DateAndTime.Match(text);
        int year = Number(match, "year");
        int month = Number(match, "month");
        int day = Number(match, "day");
        return month is >= 1 and <= 12 && day is >= 1 and <= 31
            ? ReadParts(match, match.Groups["yearSign"].Success ? -year : year, month, day, isTimeAlone: false)
            : null;
    }

    private static SqlTimeValue? ReadParts(Match match, int year, int month, int day, bool isTimeAlone)
    {
        SqlCivilTime civil = new(year, month, day, Number(match, "hour"), Number(match, "minute"), Second(match));
        bool isTimeOfDay = civil is { Hour: <= 24, Minute: <= 59, Second: < 60 };
        return isTimeOfDay && year >= SqlJulianDay.FirstYear ? InZone(match, SqlTimeValue.At(civil) with { IsTimeAlone = isTimeAlone }) : null;
    }

    /// <summary>
    /// Takes the time zone suffix off: a non-zero one is "subtracted from the indicated date and time". Observed, sqlite3
    /// 3.50.4: <c>+00:00</c>, unlike <c>Z</c>, does not make the value known to be UTC.
    /// </summary>
    private static SqlTimeValue? InZone(Match match, SqlTimeValue value)
    {
        if (match.Groups["zulu"].Success)
        {
            return value with { Zone = SqlTimeZoneKnowledge.Utc };
        }

        if (ReadZoneShift(match) is not { } shift)
        {
            return null;
        }

        SqlTimeValue zoned = value with { Instant = value.Instant + shift, ZoneShift = shift };
        return shift == 0 || value.IsTimeAlone ? zoned : zoned.Shift(0);
    }

    /// <summary>
    /// The milliseconds that take a <c>[+-]HH:MM</c> suffix to UTC, 0 without one, or null past 14 hours or 59 minutes.
    /// </summary>
    private static long? ReadZoneShift(Match match)
    {
        int hour = Number(match, "zoneHour");
        int minute = Number(match, "zoneMinute");
        long offset = (hour * SqlJulianDay.MillisecondsPerHour) + (minute * SqlJulianDay.MillisecondsPerMinute);
        long shift = match.Groups["zoneSign"].Value == "-" ? offset : -offset;
        return hour <= 14 && minute <= 59 ? shift : null;
    }

    private static double Second(Match match)
    {
        Group fraction = match.Groups["fraction"];
        double part = fraction.Success ? double.Parse(fraction.ValueSpan, NumberStyles.Float, CultureInfo.InvariantCulture) : 0;
        return Number(match, "second") + Math.Min(part, LargestFraction);
    }

    /// <summary>The number a group of digits spells, or 0 when the group is not there.</summary>
    private static int Number(Match match, string group) =>
        match.Groups[group].Success ? int.Parse(match.Groups[group].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture) : 0;
}
