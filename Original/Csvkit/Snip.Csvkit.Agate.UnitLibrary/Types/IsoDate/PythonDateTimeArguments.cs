using System.Globalization;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.Types.IsoDate;

/// <summary>
/// CPython 3.14's argument checks for <c>datetime.date</c> and <c>datetime.time</c>
/// (<c>Modules/_datetimemodule.c</c>, <c>check_date_args</c> and <c>check_time_args</c>), with their
/// <c>ValueError</c> text, and the <c>OverflowError</c> date arithmetic raises.
/// </summary>
internal static class PythonDateTimeArguments
{
    private const int MinYear = 1;
    private const int MaxYear = 9999;

    /// <summary>Ports <c>check_date_args</c> (lines 647-668) and builds the date.</summary>
    /// <param name="year">The year.</param>
    /// <param name="month">The month.</param>
    /// <param name="day">The day.</param>
    /// <returns>The date.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> when a part is out of range.</exception>
    public static DateOnly CheckDate(long year, long month, long day)
    {
        if (!IsWithin(year, MinYear, MaxYear))
        {
            throw ValueError($"year must be in {MinYear}..{MaxYear}, not {year}");
        }

        if (!IsWithin(month, 1, 12))
        {
            throw ValueError($"month must be in 1..12, not {month}");
        }

        int daysInMonth = DateTime.DaysInMonth((int)year, (int)month);
        return IsWithin(day, 1, daysInMonth)
            ? new DateOnly((int)year, (int)month, (int)day)
            : throw ValueError($"day {day} must be in range 1..{daysInMonth} for month {month} in year {year}");
    }

    private static bool IsWithin(long value, long minimum, long maximum) => value >= minimum && value <= maximum;

    /// <summary>Ports <c>check_time_args</c> (lines 674-692) for the hour, minute, second and microsecond.</summary>
    /// <param name="hour">The hour.</param>
    /// <param name="minute">The minute.</param>
    /// <param name="second">The second.</param>
    /// <param name="microsecond">The microsecond.</param>
    /// <exception cref="PythonException"><c>ValueError</c> when a part is out of range.</exception>
    public static void CheckTime(long hour, long minute, long second, long microsecond)
    {
        CheckTimePart("hour", hour, 23);
        CheckTimePart("minute", minute, 59);
        CheckTimePart("second", second, 59);
        CheckTimePart("microsecond", microsecond, 999_999);
    }

    /// <summary>
    /// Ports <c>date + timedelta(days=...)</c> (<c>add_date_timedelta</c> line 3452, and <c>normalize_y_m_d</c>
    /// lines 759-818): the date that many days on.
    /// </summary>
    /// <param name="date">The date.</param>
    /// <param name="days">The days to add, which may be negative.</param>
    /// <returns>The date.</returns>
    /// <exception cref="PythonException"><c>OverflowError</c> when the result is outside years 1 to 9999.</exception>
    public static DateOnly AddDays(DateOnly date, long days)
    {
        long dayNumber = date.DayNumber + days;
        return dayNumber < DateOnly.MinValue.DayNumber || dayNumber > DateOnly.MaxValue.DayNumber
            ? throw new PythonException("OverflowError", "date value out of range")
            : DateOnly.FromDayNumber((int)dayNumber);
    }

    private static void CheckTimePart(string name, long value, long maximum)
    {
        if (!IsWithin(value, 0, maximum))
        {
            throw ValueError($"{name} must be in 0..{maximum}, not {value}");
        }
    }

    private static PythonException ValueError(FormattableString message) =>
        new("ValueError", message.ToString(CultureInfo.InvariantCulture));
}
