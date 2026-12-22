using System.Globalization;

namespace Snip.Csvkit.Sql.Functions.DateTime;

/// <summary>The texts <c>date()</c>, <c>time()</c> and <c>datetime()</c> are made of, and the Unix time of an instant.</summary>
internal static class SqlTimeOutput
{
    /// <summary><c>YYYY-MM-DD</c>; a year before 0 is <c>-YYYY</c> (observed, sqlite3 3.50.4).</summary>
    internal static string Date(SqlTimeValue time)
    {
        SqlCivilTime civil = time.Civil;
        return string.Create(CultureInfo.InvariantCulture, $"{civil.Year:0000}-{civil.Month:00}-{civil.Day:00}");
    }

    /// <summary><c>HH:MM:SS</c>, or <c>HH:MM:SS.SSS</c> with <c>subsec</c>.</summary>
    internal static string Time(SqlTimeValue time)
    {
        SqlCivilTime civil = time.Civil;
        string milliseconds = time.ShowsMilliseconds
            ? string.Create(CultureInfo.InvariantCulture, $".{civil.SecondMilliseconds % SqlJulianDay.MillisecondsPerSecond:000}")
            : string.Empty;
        return string.Create(CultureInfo.InvariantCulture, $"{civil.Hour:00}:{civil.Minute:00}:{(int)civil.Second:00}") + milliseconds;
    }

    /// <summary>A number padded with zeros to a width its sign counts in, as C's <c>%04d</c> pads.</summary>
    internal static string PadWithZeros(int number, int width) =>
        number < 0
            ? "-" + Math.Abs(number).ToString(CultureInfo.InvariantCulture).PadLeft(width - 1, '0')
            : number.ToString(CultureInfo.InvariantCulture).PadLeft(width, '0');

    /// <summary>Whole seconds since 1970-01-01, rounded down.</summary>
    internal static long UnixSeconds(SqlTimeValue time) =>
        (time.Instant / SqlJulianDay.MillisecondsPerSecond) - (SqlJulianDay.UnixEpoch / SqlJulianDay.MillisecondsPerSecond);

    /// <summary>Seconds since 1970-01-01 with their milliseconds.</summary>
    internal static double UnixSecondsWithFraction(SqlTimeValue time) =>
        (time.Instant - SqlJulianDay.UnixEpoch) / (double)SqlJulianDay.MillisecondsPerSecond;

    /// <summary>The Julian day number with its fraction.</summary>
    internal static double JulianDay(SqlTimeValue time) => time.Instant / (double)SqlJulianDay.MillisecondsPerDay;
}
