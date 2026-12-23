namespace Snip.Jq.Builtins.Dates;

/// <summary>The week numbers every platform's <c>strftime</c> takes from the day of the week and of the year.</summary>
internal static class JqWeekNumbers
{
    /// <summary>Gets <c>%U</c>, the week of the year counted from its first Sunday.</summary>
    /// <param name="time">The fields.</param>
    /// <returns>The week.</returns>
    public static long SundayWeek(JqBrokenDownTime time) => (time.YearDay + 7 - time.WeekDay) / 7;

    /// <summary>Gets <c>%W</c>, the week of the year counted from its first Monday.</summary>
    /// <param name="time">The fields.</param>
    /// <returns>The week.</returns>
    public static long MondayWeek(JqBrokenDownTime time) => (time.YearDay + 7 - ((time.WeekDay + 6) % 7)) / 7;

    /// <summary>Gets <c>%G</c> and <c>%V</c>, the ISO 8601 year and week.</summary>
    /// <param name="time">The fields.</param>
    /// <returns>The year and the week.</returns>
    public static (long Year, long Week) IsoWeek(JqBrokenDownTime time)
    {
        long year = time.FullYear;
        long days = IsoWeekDays(time.YearDay, time.WeekDay);
        if (days < 0)
        {
            year--;
            days = IsoWeekDays(time.YearDay + JqCalendar.DaysInYear(year), time.WeekDay);
        }
        else
        {
            long nextYearDays = IsoWeekDays(time.YearDay - JqCalendar.DaysInYear(year), time.WeekDay);
            if (nextYearDays >= 0)
            {
                year++;
                days = nextYearDays;
            }
        }

        return (year, (days / 7) + 1);
    }

    private static long IsoWeekDays(long yearDay, int weekDay)
    {
        const int Thursday = 4;
        const int Monday = 1;
        const int BigEnoughMultipleOfSeven = 378;
        return yearDay - ((yearDay - weekDay + Thursday + BigEnoughMultipleOfSeven) % 7) + Thursday - Monday;
    }
}
