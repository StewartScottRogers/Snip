using System.Globalization;
using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.Excel;

/// <summary>
/// openpyxl 3.1.5's <c>openpyxl/utils/datetime.py</c>: <c>from_excel</c>, which turns a serial number in a date
/// format into a <c>datetime</c>, <c>time</c> or <c>timedelta</c>, and <c>from_ISO8601</c>, which reads a cell of
/// type <c>d</c>.
/// </summary>
internal static class OpenpyxlDates
{
    private const long MicrosecondsPerDay = 86_400_000_000;
    private const long MaxTimeDeltaDays = 999_999_999;

    /// <summary><c>WINDOWS_EPOCH</c>, 1899-12-30.</summary>
    public static readonly DateTime WindowsEpoch = new(1899, 12, 30, 0, 0, 0, DateTimeKind.Unspecified);

    /// <summary><c>MAC_EPOCH</c>, 1904-01-01, used when the workbook's <c>date1904</c> is set.</summary>
    public static readonly DateTime MacEpoch = new(1904, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

    /// <summary>
    /// <c>from_excel(value, epoch, timedelta)</c> (lines 92-110): a <c>timedelta</c> of <paramref name="value"/> days
    /// rounded to milliseconds; a <c>time</c> for a serial in [0, 1); otherwise the epoch plus the whole days (one
    /// more below 60 for the 1900 epoch, Excel's leap day) plus the fraction rounded to milliseconds.
    /// </summary>
    /// <param name="value">The serial number.</param>
    /// <param name="epoch">The workbook's epoch.</param>
    /// <param name="asTimeDelta">Whether the cell's format is a duration (<c>is_timedelta_format</c>).</param>
    /// <returns>The value, or <see langword="null"/> where Python raises <c>OverflowError</c> or <c>ValueError</c>.</returns>
    public static object? FromExcel(double value, DateTime epoch, bool asTimeDelta)
    {
        if (!double.IsFinite(value))
        {
            return null;
        }

        return asTimeDelta ? TimeDeltaFromDays(value) : DateTimeFromSerial(value, epoch);
    }

    /// <summary>
    /// <c>from_ISO8601(text)</c> (lines 41-77): a date, a time, a datetime or a <c>PT…H…M…S</c> duration.
    /// </summary>
    /// <param name="text">The cell's text, not empty.</param>
    /// <returns>The value.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> for text that is neither, or a field out of range.</exception>
    public static object FromIso8601(string text)
    {
        Match match = IsoPattern.Match(text);
        if (match.Groups["date"].Success || match.Groups["time"].Success)
        {
            return FromIsoMatch(match);
        }

        Match duration = DurationPattern.Match(text);
        if (duration.Groups["hours"].Success || duration.Groups["minutes"].Success || duration.Groups["seconds"].Success)
        {
            decimal microseconds = (IsoNumber(duration, "hours") * 3600m + IsoNumber(duration, "minutes") * 60m + IsoNumber(duration, "seconds")) * 1_000_000m;
            return new PythonTimeDelta(0, 0, (long)decimal.Round(microseconds, MidpointRounding.ToEven));
        }

        throw new PythonException("ValueError", $"Invalid datetime value {text}");
    }

    /// <summary>
    /// CPython's checks of <c>date(year, month, day)</c> and <c>time(hour, minute, second)</c>, with their messages.
    /// </summary>
    /// <param name="year">The year, or <see langword="null"/> for a time.</param>
    /// <param name="month">The month.</param>
    /// <param name="day">The day.</param>
    /// <param name="time">The hour, minute and second, or <see langword="null"/> for a date.</param>
    /// <exception cref="PythonException"><c>ValueError</c> for a field out of range.</exception>
    public static void Validate(int? year, int month, int day, (int Hour, int Minute, int Second)? time)
    {
        string? error = year is int y ? DateError(y, month, day) : null;
        error ??= time is { } t ? TimeError(t.Hour, t.Minute, t.Second) : null;
        if (error is not null)
        {
            throw new PythonException("ValueError", error);
        }
    }

    private static string? DateError(int year, int month, int day)
    {
        return OutOfRange(year, 1, 9999, string.Create(CultureInfo.InvariantCulture, $"year {year} is out of range"))
            ?? OutOfRange(month, 1, 12, "month must be in 1..12")
            ?? OutOfRange(day, 1, DateTime.DaysInMonth(year, month), "day is out of range for month");
    }

    private static string? OutOfRange(int value, int minimum, int maximum, string message) => value < minimum || value > maximum ? message : null;

    private static string? TimeError(int hour, int minute, int second)
    {
        return OutOfRange(hour, 0, 23, "hour must be in 0..23")
            ?? OutOfRange(minute, 0, 59, "minute must be in 0..59")
            ?? OutOfRange(second, 0, 59, "second must be in 0..59");
    }

    private static object FromIsoMatch(Match match)
    {
        int year = IsoInteger(match, "year");
        int month = IsoInteger(match, "month");
        int day = IsoInteger(match, "day");
        int hour = IsoInteger(match, "hour");
        int minute = IsoInteger(match, "minute");
        int second = IsoInteger(match, "second");
        int microsecond = match.Groups["microsecond"].Success
            ? (int)(double.Parse(match.Groups["microsecond"].Value, CultureInfo.InvariantCulture) * 1_000_000)
            : 0;
        if (!match.Groups["date"].Success)
        {
            Validate(null, 0, 0, (hour, minute, second));
            return new PythonTime(hour, minute, second, microsecond);
        }

        if (!match.Groups["time"].Success)
        {
            Validate(year, month, day, null);
            return new PythonDate(new DateOnly(year, month, day));
        }

        Validate(year, month, day, (hour, minute, second));
        return new PythonDateTime(new DateTime(year, month, day, hour, minute, second, DateTimeKind.Unspecified).AddTicks(microsecond * 10L), null);
    }

    private static int IsoInteger(Match match, string name) =>
        match.Groups[name].Success ? int.Parse(match.Groups[name].Value, CultureInfo.InvariantCulture) : 0;

    private static decimal IsoNumber(Match match, string name) =>
        match.Groups[name].Success ? decimal.Parse(match.Groups[name].Value, CultureInfo.InvariantCulture) : 0m;

    /// <summary>
    /// Lines 96-101: <c>timedelta(days=value)</c> as CPython builds it from a float (whole days, whole seconds of the
    /// fraction, then the rest rounded to microseconds), then rounded to milliseconds when it has microseconds.
    /// </summary>
    private static PythonTimeDelta? TimeDeltaFromDays(double value)
    {
        if (Math.Abs(value) > 1e12)
        {
            return null;
        }

        double wholeDays = Math.Truncate(value);
        double daySeconds = (value - wholeDays) * 86400.0;
        double wholeSeconds = Math.Truncate(daySeconds);
        double microseconds = Math.Round((daySeconds - wholeSeconds) * 1e6, MidpointRounding.ToEven);
        decimal total = ((decimal)wholeDays * MicrosecondsPerDay) + ((decimal)wholeSeconds * 1_000_000m) + (decimal)microseconds;
        decimal seconds = decimal.Floor(total / 1_000_000m);
        decimal rest = total - (seconds * 1_000_000m);
        if (rest != 0)
        {
            total = (seconds * 1_000_000m) + (decimal.Round(rest / 1000m, MidpointRounding.ToEven) * 1000m);
        }

        decimal days = decimal.Floor(total / MicrosecondsPerDay);
        return Math.Abs(days) > MaxTimeDeltaDays ? null : new PythonTimeDelta((long)days, 0, (long)(total - (days * MicrosecondsPerDay)));
    }

    /// <summary>Lines 102-110: <c>divmod(value, 1)</c>, the fraction in milliseconds, a time below 1, else the epoch plus both.</summary>
    private static object? DateTimeFromSerial(double value, DateTime epoch)
    {
        double fraction = value % 1.0;
        if (fraction < 0)
        {
            fraction += 1.0;
        }

        double day = Math.Floor(value);
        long milliseconds = (long)Math.Round(fraction * 86400 * 1000, MidpointRounding.ToEven);
        if (IsTimeOfDay(value, milliseconds))
        {
            TimeSpan timeOfDay = TimeSpan.FromMilliseconds(milliseconds);
            return new PythonTime(timeOfDay.Hours, timeOfDay.Minutes, timeOfDay.Seconds, timeOfDay.Milliseconds * 1000);
        }

        return AddToEpoch(epoch, IsBeforeLeapDay(value, epoch) ? day + 1 : day, milliseconds);
    }

    /// <summary>Line 103: a serial in [0, 1) is a time, unless its milliseconds round up to a whole day.</summary>
    private static bool IsTimeOfDay(double value, long milliseconds) => value is >= 0 and < 1 && milliseconds < 86_400_000;

    /// <summary>Line 106: Excel's 1900 calendar has a 29 February, so a Windows serial below 60 is one day later.</summary>
    private static bool IsBeforeLeapDay(double value, DateTime epoch) => value is > 0 and < 60 && epoch == WindowsEpoch;

    private static PythonDateTime? AddToEpoch(DateTime epoch, double day, long milliseconds)
    {
        double ticks = epoch.Ticks + (day * TimeSpan.TicksPerDay) + (milliseconds * (double)TimeSpan.TicksPerMillisecond);
        if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks)
        {
            return null;
        }

        return new PythonDateTime(epoch.AddTicks(((long)day * TimeSpan.TicksPerDay) + (milliseconds * TimeSpan.TicksPerMillisecond)), null);
    }

    private static readonly Regex IsoPattern = new(@"^(?<date>(?<year>[0-9]{4})-(?<month>[0-9]{2})-(?<day>[0-9]{2}))?T?(?<time>(?<hour>[0-9]{2}):(?<minute>[0-9]{2})(?::(?<second>[0-9]{2})(?<microsecond>\.[0-9]{1,3})?)?)?Z?", RegexOptions.CultureInvariant);

    private static readonly Regex DurationPattern = new(@"^PT(?:(?<hours>[0-9]+)H)?(?:(?<minutes>[0-9]+)M)?(?:(?<seconds>[0-9]+(?:\.[0-9]{1,3})?)S)?", RegexOptions.CultureInvariant);
}
