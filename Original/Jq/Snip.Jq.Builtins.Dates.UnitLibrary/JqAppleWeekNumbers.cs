namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// The week numbers Apple's <c>strftime</c> writes (ADR-0211). They differ from <see cref="JqWeekNumbers"/> only for a day of
/// the week or of the year out of range, which reaches <c>strftime</c> when <c>timegm</c> or <c>mktime</c> could not make the time.
/// </summary>
internal static class JqAppleWeekNumbers
{
    /// <summary>Gets <c>%W</c>, the week of the year counted from its first Monday.</summary>
    /// <param name="time">The fields.</param>
    /// <returns>The week.</returns>
    public static long MondayWeek(JqBrokenDownTime time) => (time.YearDay + 7 - (time.WeekDay == 0 ? 6 : time.WeekDay - 1)) / 7;

    /// <summary>
    /// Gets <c>%G</c> and <c>%V</c>, the ISO 8601 year and week. Any day past the year's last week is in week 1 of the next.
    /// </summary>
    /// <param name="time">The fields.</param>
    /// <returns>The year and the week.</returns>
    public static (long Year, long Week) IsoWeek(JqBrokenDownTime time)
    {
        long year = time.FullYear;
        int yearDay = time.YearDay;
        while (true)
        {
            int daysInYear = JqCalendar.DaysInYear(year);
            int firstWeekStart = ((yearDay + 11 - time.WeekDay) % 7) - 3;
            int nextFirstWeekStart = firstWeekStart - (daysInYear % 7);
            nextFirstWeekStart += daysInYear + (nextFirstWeekStart < -3 ? 7 : 0);
            if (yearDay >= nextFirstWeekStart)
            {
                return (year + 1, 1);
            }

            if (yearDay >= firstWeekStart)
            {
                return (year, ((yearDay - firstWeekStart) / 7) + 1);
            }

            year--;
            yearDay += JqCalendar.DaysInYear(year);
        }
    }
}
