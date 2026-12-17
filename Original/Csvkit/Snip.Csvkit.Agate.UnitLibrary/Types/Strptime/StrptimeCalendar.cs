using System.Globalization;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.Types.Strptime;

/// <summary>
/// The <c>datetime.date</c> arithmetic <c>_strptime</c> calls, from CPython 3.14's
/// <c>Modules/_datetimemodule.c</c> (<c>check_date_args</c>, <c>check_time_args</c>,
/// <c>date.toordinal</c>, <c>date.fromordinal</c>, <c>iso_to_ymd</c>) and <c>calendar.isleap</c>,
/// with their <c>ValueError</c> texts.
/// </summary>
internal static class StrptimeCalendar
{
    private const int MinYear = 1;
    private const int MaxYear = 9999;
    private static readonly int MaxOrdinal = DateOnly.MaxValue.DayNumber + 1;

    /// <summary>Ports <c>calendar.isleap</c>, for any year, zero included.</summary>
    /// <param name="year">The year.</param>
    /// <returns>Whether the year is a leap year.</returns>
    public static bool IsLeap(int year) => year % 4 == 0 && (year % 100 != 0 || year % 400 == 0);

    /// <summary>Ports <c>datetime_date(year, month, day)</c>: <c>check_date_args</c> (lines 648-668).</summary>
    /// <param name="year">The year.</param>
    /// <param name="month">The month.</param>
    /// <param name="day">The day of the month.</param>
    /// <returns>The date.</returns>
    /// <exception cref="PythonException">A <c>ValueError</c> naming the field out of range.</exception>
    public static DateOnly Date(int year, int month, int day)
    {
        CheckYear(year);
        if (month < 1 || month > 12)
        {
            throw ValueError($"month must be in 1..12, not {month}");
        }

        int daysInMonth = DateTime.DaysInMonth(year, month);
        if (day < 1 || day > daysInMonth)
        {
            throw ValueError($"day {day} must be in range 1..{daysInMonth} for month {month} in year {year}");
        }

        return new DateOnly(year, month, day);
    }

    /// <summary>
    /// Ports <c>check_time_args</c>'s second test (lines 684-687), the only one <c>strptime</c> can
    /// fail: <c>%H</c>, <c>%I</c>, <c>%M</c> and <c>%f</c> cannot match out of range, but <c>%S</c>
    /// matches 60 and 61.
    /// </summary>
    /// <param name="second">The second.</param>
    /// <exception cref="PythonException">The second is past 59.</exception>
    public static void CheckSecond(int second)
    {
        if (second > 59)
        {
            throw ValueError($"second must be in 0..59, not {second}");
        }
    }

    /// <summary>Ports <c>date.toordinal</c>: 1 for 0001-01-01.</summary>
    /// <param name="date">The date.</param>
    /// <returns>The proleptic Gregorian ordinal.</returns>
    public static int ToOrdinal(DateOnly date) => date.DayNumber + 1;

    /// <summary>Ports <c>date.weekday</c>: Monday is 0.</summary>
    /// <param name="date">The date.</param>
    /// <returns>The weekday, Monday 0 to Sunday 6.</returns>
    public static int Weekday(DateOnly date) => ((int)date.DayOfWeek + 6) % 7;

    /// <summary>
    /// Ports <c>date.fromordinal</c> (lines 3320-3335): <c>ord_to_ymd</c> past 9999-12-31 gives year
    /// 10000, which <c>check_date_args</c> refuses.
    /// </summary>
    /// <param name="ordinal">The ordinal, at least 1.</param>
    /// <returns>The date.</returns>
    /// <exception cref="PythonException">The ordinal is past 9999-12-31.</exception>
    public static DateOnly FromOrdinal(int ordinal) =>
        ordinal > MaxOrdinal ? throw YearOutOfRange(MaxYear + 1) : DateOnly.FromDayNumber(ordinal - 1);

    /// <summary>Ports <c>date.fromisocalendar</c> through <c>iso_to_ymd</c> (lines 589-622, 3385-3418).</summary>
    /// <param name="isoYear">The ISO year.</param>
    /// <param name="isoWeek">The ISO week.</param>
    /// <param name="isoDay">The ISO weekday, Monday 1 to Sunday 7.</param>
    /// <returns>The date.</returns>
    /// <exception cref="PythonException">The year or week is out of range.</exception>
    public static DateOnly FromIsoCalendar(int isoYear, int isoWeek, int isoDay)
    {
        if (isoYear < MinYear || isoYear > MaxYear)
        {
            throw YearOutOfRange(isoYear);
        }

        CheckIsoWeek(isoYear, isoWeek);
        return FromOrdinal(IsoWeek1Monday(isoYear) + ((isoWeek - 1) * 7) + isoDay - 1);
    }

    /// <summary>Ports <c>iso_to_ymd</c>'s week test: 1 to 52, or 53 in a year that has it.</summary>
    private static void CheckIsoWeek(int isoYear, int isoWeek)
    {
        if ((isoWeek <= 0 || isoWeek >= 53) && !HasWeek53(isoYear, isoWeek))
        {
            throw ValueError($"Invalid week: {isoWeek}");
        }
    }

    /// <summary>Ports <c>iso_week1_monday</c>: the ordinal of the Monday of ISO week 1.</summary>
    private static int IsoWeek1Monday(int isoYear)
    {
        int firstDay = ToOrdinal(new DateOnly(isoYear, 1, 1));
        int firstWeekday = (firstDay + 6) % 7;
        return firstDay - firstWeekday + (firstWeekday > 3 ? 7 : 0);
    }

    /// <summary>Ports <c>iso_to_ymd</c>'s test: week 53 exists in a year starting on a Thursday, or a leap year starting on a Wednesday.</summary>
    private static bool HasWeek53(int isoYear, int isoWeek)
    {
        int firstWeekday = Weekday(new DateOnly(isoYear, 1, 1));
        return isoWeek == 53 && (firstWeekday == 3 || (firstWeekday == 2 && IsLeap(isoYear)));
    }

    /// <summary>Ports <c>check_date_args</c>'s year test, also <c>iso_to_ymd</c>'s -4.</summary>
    private static void CheckYear(int year)
    {
        if (year < MinYear || year > MaxYear)
        {
            throw YearOutOfRange(year);
        }
    }

    private static PythonException YearOutOfRange(int year) => ValueError($"year must be in {MinYear}..{MaxYear}, not {year}");

    private static PythonException ValueError(FormattableString message) =>
        new("ValueError", message.ToString(CultureInfo.InvariantCulture));
}
