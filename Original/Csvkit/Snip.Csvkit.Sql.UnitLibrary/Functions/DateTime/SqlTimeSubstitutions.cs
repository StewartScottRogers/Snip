using System.Globalization;
using Snip.Csvkit.Sql.Functions.Scalar.Printf;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.DateTime;

/// <summary>
/// The <c>%</c> substitutions of <c>strftime()</c> (<c>lang_datefunc.html</c> section 1). Observed, sqlite3 3.50.4:
/// <c>%e</c>, <c>%k</c> and <c>%l</c> pad with a space; <c>%Y</c> and <c>%G</c> are four characters wide with the sign
/// (<c>-044</c>), in <c>%F</c> too, where <c>date()</c> writes <c>-0044</c>; hour 24 is <c>12</c> <c>PM</c>.
/// </summary>
internal static class SqlTimeSubstitutions
{
    private const int DaysPerWeek = 7;

    private static readonly Dictionary<char, Func<SqlTimeValue, string>> ByLetter = new()
    {
        ['d'] = time => TwoDigits(time.Civil.Day),
        ['e'] = time => PadWithSpace(time.Civil.Day),
        ['f'] = time => Printf("%06.3f", time.Civil.Second),
        ['F'] = time => $"{Year(time.Civil.Year)}-{TwoDigits(time.Civil.Month)}-{TwoDigits(time.Civil.Day)}",
        ['G'] = time => Year(ThursdayOf(time).Year),
        ['g'] = time => SqlTimeOutput.PadWithZeros(ThursdayOf(time).Year % 100, 2),
        ['H'] = time => TwoDigits(time.Civil.Hour),
        ['I'] = time => TwoDigits(HourOnClock(time)),
        ['j'] = time => (DaysSinceNewYear(time, time.Instant) + 1).ToString("000", CultureInfo.InvariantCulture),
        ['J'] = time => Printf("%.16g", SqlTimeOutput.JulianDay(time)),
        ['k'] = time => PadWithSpace(time.Civil.Hour),
        ['l'] = time => PadWithSpace(HourOnClock(time)),
        ['m'] = time => TwoDigits(time.Civil.Month),
        ['M'] = time => TwoDigits(time.Civil.Minute),
        ['p'] = time => time.Civil.Hour >= 12 ? "PM" : "AM",
        ['P'] = time => time.Civil.Hour >= 12 ? "pm" : "am",
        ['R'] = time => HourAndMinute(time),
        ['s'] = UnixTime,
        ['S'] = time => TwoDigits((int)time.Civil.Second),
        ['T'] = time => $"{HourAndMinute(time)}:{TwoDigits((int)time.Civil.Second)}",
        ['u'] = time => SqlTimeOutput.PadWithZeros(DaysSinceMonday(time) + 1, 1),
        ['U'] = time => WeekOfYear(time, SqlJulianDay.DayOfWeek(time.Instant)),
        ['V'] = time => TwoDigits((ThursdayOf(time).DayOfYear / DaysPerWeek) + 1),
        ['w'] = time => SqlTimeOutput.PadWithZeros(SqlJulianDay.DayOfWeek(time.Instant), 1),
        ['W'] = time => WeekOfYear(time, DaysSinceMonday(time)),
        ['Y'] = time => Year(time.Civil.Year),
        ['%'] = _ => "%",
    };

    /// <summary>The substitution for the letter after a <c>%</c>.</summary>
    /// <returns>The text it writes for a time, or null when there is none for the letter.</returns>
    internal static Func<SqlTimeValue, string>? Find(char letter) => ByLetter.GetValueOrDefault(letter);

    private static string UnixTime(SqlTimeValue time) => time.ShowsMilliseconds
        ? SqlTimeOutput.UnixSecondsWithFraction(time).ToString("F3", CultureInfo.InvariantCulture)
        : SqlTimeOutput.UnixSeconds(time).ToString(CultureInfo.InvariantCulture);

    private static string HourAndMinute(SqlTimeValue time) => $"{TwoDigits(time.Civil.Hour)}:{TwoDigits(time.Civil.Minute)}";

    private static int HourOnClock(SqlTimeValue time) => ((time.Civil.Hour + 11) % 12) + 1;

    private static int DaysSinceMonday(SqlTimeValue time) => (SqlJulianDay.DayOfWeek(time.Instant) + 6) % DaysPerWeek;

    /// <summary>
    /// The days from 1 January, at the time shown, to the instant. With hour 24 that can be a day less than the date shown
    /// says: <c>strftime('%F %j','2023-06-30 24:30')</c> is <c>2023-07-01 181</c> (observed, sqlite3 3.50.4).
    /// </summary>
    private static int DaysSinceNewYear(SqlTimeValue time, long instant)
    {
        int year = instant == time.Instant ? time.Civil.Year : SqlJulianDay.DateOf(instant).Year;
        long sinceNewYear = instant - (time.Civil with { Year = year, Month = 1, Day = 1 }).Instant;
        return (int)((sinceNewYear + (SqlJulianDay.MillisecondsPerDay / 2)) / SqlJulianDay.MillisecondsPerDay);
    }

    /// <summary>The week of the year, week 1 starting on the first day that starts a week.</summary>
    private static string WeekOfYear(SqlTimeValue time, int daysSinceWeekStart) =>
        TwoDigits((DaysSinceNewYear(time, time.Instant) + DaysPerWeek - daysSinceWeekStart) / DaysPerWeek);

    /// <summary>
    /// The Thursday of the instant's Monday-to-Sunday week, whose year is the ISO 8601 year and whose day of the year
    /// (from 0) counts the ISO weeks.
    /// </summary>
    private static (int Year, int DayOfYear) ThursdayOf(SqlTimeValue time)
    {
        long thursday = time.Instant + ((3 - DaysSinceMonday(time)) * SqlJulianDay.MillisecondsPerDay);
        return (SqlJulianDay.DateOf(thursday).Year, DaysSinceNewYear(time, thursday));
    }

    private static string Year(int year) => SqlTimeOutput.PadWithZeros(year, 4);

    private static string TwoDigits(int number) => number.ToString("00", CultureInfo.InvariantCulture);

    private static string PadWithSpace(int number) => number.ToString(CultureInfo.InvariantCulture).PadLeft(2);

    private static string Printf(string format, double number) =>
        SqlPrintf.Format(format, new SqlPrintfArguments([SqlValue.FromReal(number)], 0)).Text;
}
