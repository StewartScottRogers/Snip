namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// When clocks change in a year, as a <c>TZ</c> string gives it. The default value is the 1st of January at
/// midnight, which is what glibc answers with when it read no rule.
/// </summary>
/// <param name="Kind">How <paramref name="Day"/> is counted.</param>
/// <param name="Day">The day, or the weekday from 0 for Sunday.</param>
/// <param name="Month">The month from 1, for a weekday of a month.</param>
/// <param name="Week">The week from 1, for a weekday of a month.</param>
/// <param name="TimeSeconds">The local time of the change, in seconds after that day's midnight.</param>
internal readonly record struct JqZoneRule(JqRuleDayKind Kind, int Day, int Month, int Week, long TimeSeconds)
{
    /// <summary>The time of a change whose rule gives none: 02:00.</summary>
    public const long UsualTimeSeconds = 7200;

    /// <summary>Gets the second Sunday of March, where daylight saving time starts when a <c>TZ</c> string has no rules.</summary>
    public static JqZoneRule UnitedStatesStart => new(JqRuleDayKind.WeekDayOfMonth, 0, 3, 2, UsualTimeSeconds);

    /// <summary>Gets the first Sunday of November, where it then ends.</summary>
    public static JqZoneRule UnitedStatesEnd => new(JqRuleDayKind.WeekDayOfMonth, 0, 11, 1, UsualTimeSeconds);

    /// <summary>Gets the day this rule falls on in a year, as days after the 1st of January.</summary>
    /// <param name="year">The year, as written.</param>
    /// <returns>The day of the year from 0.</returns>
    public long DayOfYear(long year) => Kind switch
    {
        JqRuleDayKind.JulianDay => Day - 1 + (JqCalendar.IsLeapYear(year) && Day >= 60 ? 1 : 0),
        JqRuleDayKind.WeekDayOfMonth => WeekDayOfMonth(year),
        _ => Day,
    };

    private long WeekDayOfMonth(long year)
    {
        long newYear = JqCalendar.DaysFromCivil(year, 1, 1);
        long monthStart = JqCalendar.DaysFromCivil(year, Month, 1);
        long nextMonthStart = Month == 12 ? JqCalendar.DaysFromCivil(year + 1, 1, 1) : JqCalendar.DaysFromCivil(year, Month + 1, 1);
        long day = monthStart + JqCalendar.FloorModulo(Day - JqCalendar.DayOfWeek(monthStart), 7) + ((Week - 1) * 7L);
        return (day < nextMonthStart ? day : day - 7) - newYear;
    }
}
