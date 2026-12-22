using System.Globalization;
using System.Text.RegularExpressions;
using Snip.Csvkit.Sql.Functions.Numeric;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.DateTime;

/// <summary>
/// The modifiers that add an amount of time (<c>lang_datefunc.html</c> section 3, 1 to 13): <c>NNN days</c> and its
/// kin, <c>[+-]HH:MM[:SS[.SSS]]</c> and <c>[+-]YYYY-MM-DD[ HH:MM[:SS[.SSS]]]</c>. Each answers null for a text that is
/// not one, and for a shift out of the years SQLite works in. Observed from sqlite3 3.50.4 where the page is silent, as
/// the members say.
/// </summary>
internal static class SqlTimeShift
{
    private const int MonthsPerYear = 12;

    // NNN's bounds are observed: the largest of each unit that '+NNN unit' followed by '-NNN unit' accepts.
    private static readonly Dictionary<string, (double Bound, long Milliseconds)> Units = new()
    {
        ["day"] = (5_373_485, SqlJulianDay.MillisecondsPerDay),
        ["hour"] = (128_969_998_336, SqlJulianDay.MillisecondsPerHour),
        ["minute"] = (7_737_900_007_424, SqlJulianDay.MillisecondsPerMinute),
        ["second"] = (464_269_992_787_968, SqlJulianDay.MillisecondsPerSecond),
    };

    // Any wider shift leaves the years -4713 to 9999. What is left of a fraction counts 30 or 365 days (observed).
    private static readonly Dictionary<string, (double Bound, int Months, int Days)> CalendarUnits = new()
    {
        ["month"] = (14_713 * MonthsPerYear, 1, 30),
        ["year"] = (14_713, MonthsPerYear, 365),
    };

    private static readonly Regex Amount = new(
        @"\A(?<number>[+-]?[0-9.][^ \t\n\v\f\r]*)[ \t\n\v\f\r]+(?<unit>[a-z]+?)s?\z", RegexOptions.CultureInvariant);

    private static readonly Regex Date = new(
        @"\A(?<sign>[+-])(?<year>[0-9]{4,5})-(?<month>[0-9]{2})-(?<day>[0-9]{2})(?: (?<time>[0-9].*))?\z",
        RegexOptions.CultureInvariant | RegexOptions.Singleline);

    /// <summary>
    /// Adds <c>NNN unit</c>. NNN needs a sign before a bare fraction (<c>.5 days</c> is NULL); a fraction of a month is
    /// 30 days' worth and of a year 365 days' worth.
    /// </summary>
    /// <param name="value">The value to shift.</param>
    /// <param name="modifier">The modifier, in lower case.</param>
    internal static SqlTimeValue? AddAmount(SqlTimeValue value, string modifier)
    {
        Match match = Amount.Match(modifier);
        if (!match.Success || modifier[0] == '.' || !SqlNumericText.TryRead(match.Groups["number"].Value, out SqlValue? number))
        {
            return null;
        }

        double amount = SqlNumericArguments.AsDouble(number!);
        string unit = match.Groups["unit"].Value;
        return Units.TryGetValue(unit, out (double Bound, long Milliseconds) fixedUnit)
            ? AddFixed(value, amount, fixedUnit.Bound, fixedUnit.Milliseconds)
            : AddCalendar(value, amount, unit);
    }

    /// <summary>
    /// Adds a time of day. The time, less any time zone after it, counts modulo 24 hours: <c>+24:30</c> adds 30 minutes.
    /// </summary>
    internal static SqlTimeValue? AddTime(SqlTimeValue value, string modifier)
    {
        bool isSigned = modifier[0] is '+' or '-';
        SqlTimeValue? time = SqlTimeText.ReadTime(isSigned ? modifier[1..] : modifier);
        return time is null ? null : value.Shift(modifier[0] == '-' ? -TimeOfDay(time) : TimeOfDay(time));
    }

    /// <summary>
    /// Adds years and months, then days, then the time. The year has 4 or 5 digits, the months are at most 11 and the
    /// days at most 30, and one space comes before the time.
    /// </summary>
    internal static SqlTimeValue? AddDate(SqlTimeValue value, string modifier)
    {
        Match match = Date.Match(modifier);
        SqlTimeValue? moved = match.Success ? AddDateParts(value, match) : null;
        return moved is not null && match.Groups["time"].Success
            ? AddTime(moved, match.Groups["sign"].Value + match.Groups["time"].Value)
            : moved;
    }

    /// <summary>
    /// Moves a value by whole months, keeping the day: one past the new month's end runs on into the next month, and the
    /// value remembers by how many days for <c>floor</c>.
    /// </summary>
    /// <returns>The value, or null when it has no date to move or leaves the years -4713 to 9999.</returns>
    internal static SqlTimeValue? AddMonths(SqlTimeValue value, int months)
    {
        if (!value.HasCivilTime)
        {
            return null;
        }

        SqlCivilTime civil = value.Civil;
        int monthsSinceYearZero = (civil.Year * MonthsPerYear) + civil.Month - 1 + months;
        int month = (monthsSinceYearZero % MonthsPerYear + MonthsPerYear) % MonthsPerYear;
        SqlCivilTime moved = civil with { Year = (monthsSinceYearZero - month) / MonthsPerYear, Month = month + 1 };
        return moved.Year is >= SqlJulianDay.FirstYear and <= SqlJulianDay.LastYear
            ? value.WithoutWritten(moved.Instant + value.ZoneShift) with { DaysPastMonthEnd = moved.DaysPastMonthEnd }
            : null;
    }

    private static SqlTimeValue? AddDateParts(SqlTimeValue value, Match match)
    {
        int sign = match.Groups["sign"].Value == "-" ? -1 : 1;
        int months = Number(match, "month");
        int days = Number(match, "day");
        return months < MonthsPerYear && days <= 30
            ? AddMonths(value, sign * ((Number(match, "year") * MonthsPerYear) + months))?.Shift(sign * days * SqlJulianDay.MillisecondsPerDay)
            : null;
    }

    private static SqlTimeValue? AddCalendar(SqlTimeValue value, double amount, string unit)
    {
        if (!CalendarUnits.TryGetValue(unit, out (double Bound, int Months, int Days) calendarUnit) || Math.Abs(amount) >= calendarUnit.Bound)
        {
            return null;
        }

        int whole = (int)amount;
        SqlTimeValue? moved = AddMonths(value.IsTimeAlone ? value.WithDateOfInstant() : value, whole * calendarUnit.Months);
        return moved?.Shift(RoundAwayFromZero((amount - whole) * calendarUnit.Days * SqlJulianDay.MillisecondsPerDay));
    }

    private static SqlTimeValue? AddFixed(SqlTimeValue value, double amount, double bound, long milliseconds) =>
        Math.Abs(amount) < bound
            ? value.Shift(RoundAwayFromZero(amount * milliseconds)) with { DaysPastMonthEnd = 0 }
            : null;

    private static long RoundAwayFromZero(double milliseconds) => (long)(milliseconds + (milliseconds < 0 ? -0.5 : 0.5));

    /// <summary>The milliseconds past midnight of a time read on 2000-01-01; its zone may have moved it to a day beside.</summary>
    private static long TimeOfDay(SqlTimeValue time) => SqlJulianDay.TimeOfDay(time.Instant);

    private static int Number(Match match, string group) =>
        int.Parse(match.Groups[group].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture);
}
